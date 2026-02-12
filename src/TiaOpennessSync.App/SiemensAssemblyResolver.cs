using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace TiaOpennessSync.App
{
    internal static class SiemensAssemblyResolver
    {
        private static bool configured;
        private static readonly object Sync = new object();

        public static void Configure()
        {
            lock (Sync)
            {
                if (configured)
                {
                    return;
                }

                AppDomain.CurrentDomain.AssemblyResolve += Resolve;
                configured = true;
            }
        }

        private static Assembly Resolve(object sender, ResolveEventArgs args)
        {
            var requestedName = new AssemblyName(args.Name);
            var simpleName = requestedName.Name;
            if (string.IsNullOrWhiteSpace(simpleName))
            {
                return null;
            }

            if (!simpleName.StartsWith("Siemens.", StringComparison.Ordinal))
            {
                return null;
            }

            foreach (var directory in BuildProbeDirectories())
            {
                var candidatePath = Path.Combine(directory, simpleName + ".dll");
                if (!File.Exists(candidatePath))
                {
                    continue;
                }

                try
                {
                    return Assembly.LoadFrom(candidatePath);
                }
                catch
                {
                    // Continue probing.
                }
            }

            return null;
        }

        private static IEnumerable<string> BuildProbeDirectories()
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var candidate in GetCandidates())
            {
                if (string.IsNullOrWhiteSpace(candidate))
                {
                    continue;
                }

                var fullPath = Path.GetFullPath(candidate);
                if (!Directory.Exists(fullPath))
                {
                    continue;
                }

                if (seen.Add(fullPath))
                {
                    yield return fullPath;
                }
            }
        }

        private static IEnumerable<string> GetCandidates()
        {
            yield return AppDomain.CurrentDomain.BaseDirectory;
            yield return @"C:\Program Files\Siemens\Automation\Portal V20\PublicAPI\V20";
            yield return @"C:\Program Files\Siemens\Automation\Portal V19\PublicAPI\V19";
        }
    }
}
