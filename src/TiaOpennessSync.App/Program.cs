using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using TiaOpennessSync.App.Adapters.Ignition;
using TiaOpennessSync.App.Adapters.Tia;
using TiaOpennessSync.App.Config;

namespace TiaOpennessSync.App
{
    internal static class Program
    {
        [STAThread]
        private static async Task<int> Main(string[] args)
        {
            SiemensAssemblyResolver.Configure();

            var options = AppOptions.Parse(args);
            if (options.ShowHelp)
            {
                PrintHelp();
                return 0;
            }

            try
            {
                var tiaReader = BuildTiaReader(options);
                var udts = await tiaReader.ReadUdtsAsync(CancellationToken.None);

                var jsonBuilder = new IgnitionUdtJsonBuilder(
                    new IgnitionUdtJsonOptions(
                        options.DefaultOpcServer,
                        options.DefaultNamespace,
                        options.DefaultTagGroup));
                var ignitionJson = jsonBuilder.BuildJson(udts);
                Console.WriteLine(ignitionJson);

                if (!string.IsNullOrWhiteSpace(options.IgnitionJsonOutputPath))
                {
                    WriteText(options.IgnitionJsonOutputPath, ignitionJson);
                    Console.WriteLine();
                    Console.WriteLine("Ignition JSON file: {0}", options.IgnitionJsonOutputPath);
                }

                Console.WriteLine();
                Console.WriteLine("TIA UDT rows found: {0}", udts.Count);
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("Sync failed: {0}", ex.Message);
                return 1;
            }
        }

        private static ITiaLibraryReader BuildTiaReader(AppOptions options)
        {
            if (options.UseStubTiaReader || string.IsNullOrWhiteSpace(options.TiaLibraryPath))
            {
                Console.WriteLine("TIA reader: STUB (pass --tia-library-path to use Openness).");
                return new StubTiaLibraryReader();
            }

            Console.WriteLine("TIA reader: Openness.");
            return new SiemensOpennessLibraryReader(
                new SiemensOpennessReaderOptions(
                    options.TiaLibraryPath,
                    options.TiaWithUserInterface,
                    options.ListTiaTypes));
        }

        private static void WriteText(string outputPath, string content)
        {
            var directory = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrWhiteSpace(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(outputPath, content);
        }

        private static void PrintHelp()
        {
            Console.WriteLine("TIA Openness -> Ignition UDT JSON Generator");
            Console.WriteLine("Options:");
            Console.WriteLine("  --tia-library-path <path>       Global library path (.al*).");
            Console.WriteLine("  --tia-with-ui                   Start TIA with user interface.");
            Console.WriteLine("  --list-tia-types                Print every type detected in TIA library.");
            Console.WriteLine("  --ignition-json-output <path>   Write Ignition UDT import JSON file.");
            Console.WriteLine("  --default-opc-server <value>    Default UDT parameter opc_server.");
            Console.WriteLine("  --default-namespace <value>     Default UDT parameter namespace.");
            Console.WriteLine("  --default-tag-group <value>     Default UDT parameter tag_group.");
            Console.WriteLine("  --use-stub                      Force stub TIA reader.");
            Console.WriteLine("  --help                          Show help.");
            Console.WriteLine("Environment fallback:");
            Console.WriteLine("  TIA_LIBRARY_PATH");
            Console.WriteLine("  IGNITION_JSON_OUTPUT");
            Console.WriteLine("  DEFAULT_OPC_SERVER, DEFAULT_NAMESPACE");
            Console.WriteLine("  DEFAULT_TAG_GROUP");
        }
    }
}
