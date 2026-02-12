using System;
using System.Collections.Generic;

namespace TiaOpennessSync.App.Config
{
    public sealed class AppOptions
    {
        public bool UseStubTiaReader { get; private set; }

        public bool TiaWithUserInterface { get; private set; }

        public bool ShowHelp { get; private set; }

        public bool ListTiaTypes { get; private set; }

        public string TiaLibraryPath { get; private set; }

        public string IgnitionJsonOutputPath { get; private set; }

        public string DefaultOpcServer { get; private set; }

        public string DefaultNamespace { get; private set; }

        public string DefaultTagGroup { get; private set; }

        public static AppOptions Parse(string[] args)
        {
            var options = new AppOptions();
            var map = ToMap(args);

            options.ShowHelp = map.ContainsKey("--help") || map.ContainsKey("-h");
            options.UseStubTiaReader = map.ContainsKey("--use-stub");
            options.TiaWithUserInterface = map.ContainsKey("--tia-with-ui");
            options.ListTiaTypes = map.ContainsKey("--list-tia-types");
            options.TiaLibraryPath = ReadValue(map, "--tia-library-path", "TIA_LIBRARY_PATH");
            options.IgnitionJsonOutputPath = ReadValue(map, "--ignition-json-output", "IGNITION_JSON_OUTPUT");
            options.DefaultOpcServer = ReadValue(map, "--default-opc-server", "DEFAULT_OPC_SERVER") ?? "Ignition OPC UA Server";
            options.DefaultNamespace = ReadValue(map, "--default-namespace", "DEFAULT_NAMESPACE") ?? "ns=1;s=";
            options.DefaultTagGroup = ReadValue(map, "--default-tag-group", "DEFAULT_TAG_GROUP") ?? "default";

            return options;
        }

        private static Dictionary<string, string> ToMap(string[] args)
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var index = 0;

            while (index < args.Length)
            {
                var token = args[index];
                if (!token.StartsWith("-", StringComparison.Ordinal))
                {
                    index++;
                    continue;
                }

                var nextIndex = index + 1;
                if (nextIndex < args.Length && !args[nextIndex].StartsWith("-", StringComparison.Ordinal))
                {
                    map[token] = args[nextIndex];
                    index += 2;
                    continue;
                }

                map[token] = "true";
                index++;
            }

            return map;
        }

        private static string ReadValue(IDictionary<string, string> map, string key, string environmentKey)
        {
            string value;
            if (map.TryGetValue(key, out value) && !string.IsNullOrWhiteSpace(value))
            {
                return value;
            }

            value = Environment.GetEnvironmentVariable(environmentKey);
            return string.IsNullOrWhiteSpace(value) ? null : value;
        }
    }
}
