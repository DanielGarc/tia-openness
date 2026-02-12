using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Siemens.Engineering;
using Siemens.Engineering.Library;
using Siemens.Engineering.Library.Types;
using Siemens.Engineering.SW.Types;
using TiaOpennessSync.App.Domain;

namespace TiaOpennessSync.App.Adapters.Tia
{
    public sealed class SiemensOpennessLibraryReader : ITiaLibraryReader
    {
        private readonly SiemensOpennessReaderOptions options;

        public SiemensOpennessLibraryReader(SiemensOpennessReaderOptions options)
        {
            this.options = options;
        }

        public Task<IReadOnlyList<TiaUdtType>> ReadUdtsAsync(CancellationToken cancellationToken)
        {
            ValidateOptions();

            var mode = options.WithUserInterface
                ? TiaPortalMode.WithUserInterface
                : TiaPortalMode.WithoutUserInterface;

            using (var portal = new TiaPortal(mode))
            {
                var library = portal.GlobalLibraries.Open(new FileInfo(options.LibraryPath), OpenMode.ReadOnly);
                try
                {
                    var udts = ReadUdtsFromLibrary(library, cancellationToken);
                    Console.WriteLine("TIA UDTs discovered: {0}", udts.Count);
                    return Task.FromResult((IReadOnlyList<TiaUdtType>)udts);
                }
                finally
                {
                    library.Close();
                }
            }
        }

        private void ValidateOptions()
        {
            if (string.IsNullOrWhiteSpace(options.LibraryPath))
            {
                throw new InvalidOperationException("TIA library path is required.");
            }

            if (!File.Exists(options.LibraryPath))
            {
                throw new FileNotFoundException("TIA global library file was not found.", options.LibraryPath);
            }
        }

        private List<TiaUdtType> ReadUdtsFromLibrary(GlobalLibrary library, CancellationToken cancellationToken)
        {
            var udts = new List<TiaUdtType>();
            var stack = new Stack<KeyValuePair<LibraryTypeFolder, string>>();
            stack.Push(new KeyValuePair<LibraryTypeFolder, string>(library.TypeFolder, string.Empty));

            while (stack.Count > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var current = stack.Pop();
                var folder = current.Key;
                var folderPath = current.Value;

                foreach (var libraryType in folder.Types)
                {
                    var isUdt = libraryType is PlcTypeLibraryType;
                    if (options.ListTiaTypes)
                    {
                        Console.WriteLine(
                            "[TIA TYPE] {0} | Kind={1} | Runtime={2}",
                            BuildDisplayTypePath(folderPath, libraryType.Name),
                            isUdt ? "UDT(selected)" : "Non-UDT(skipped)",
                            libraryType.GetType().FullName);
                    }

                    if (!isUdt)
                    {
                        continue;
                    }

                    foreach (var version in libraryType.Versions)
                    {
                        var versionText = version.VersionNumber == null ? "unknown" : version.VersionNumber.ToString();
                        var fields = ExportAndParseFields(version);

                        udts.Add(new TiaUdtType(libraryType.Name, versionText, folderPath, fields));

                        if (options.ListTiaTypes)
                        {
                            Console.WriteLine("[TIA UDT VERSION] {0}@{1}", BuildDisplayTypePath(folderPath, libraryType.Name), versionText);
                        }
                    }
                }

                foreach (var child in folder.Folders)
                {
                    stack.Push(new KeyValuePair<LibraryTypeFolder, string>(child, CombinePath(folderPath, child.Name)));
                }
            }

            return udts;
        }

        private static IReadOnlyList<UdtField> ExportAndParseFields(LibraryTypeVersion version)
        {
            var tempFile = Path.Combine(Path.GetTempPath(), "tia_udt_" + Guid.NewGuid().ToString("N") + ".xml");

            try
            {
                version.Export(new FileInfo(tempFile), ExportOptions.WithDefaults);
                return UdtFieldExportParser.ParseFromFile(tempFile);
            }
            catch
            {
                return new List<UdtField>();
            }
            finally
            {
                TryDelete(tempFile);
            }
        }

        private static string CombinePath(string left, string right)
        {
            if (string.IsNullOrWhiteSpace(left))
            {
                return right ?? string.Empty;
            }

            if (string.IsNullOrWhiteSpace(right))
            {
                return left;
            }

            return left.Trim('/') + "/" + right.Trim('/');
        }

        private static string BuildDisplayTypePath(string folderPath, string typeName)
        {
            if (string.IsNullOrWhiteSpace(folderPath))
            {
                return "/" + (typeName ?? string.Empty);
            }

            return "/" + folderPath.Trim('/') + "/" + (typeName ?? string.Empty);
        }

        private static void TryDelete(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                return;
            }

            try
            {
                File.Delete(path);
            }
            catch
            {
            }
        }
    }
}
