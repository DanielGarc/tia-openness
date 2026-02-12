using System;

namespace TiaOpennessSync.App.Adapters.Ignition
{
    public sealed class IgnitionUdtJsonOptions
    {
        public IgnitionUdtJsonOptions(
            string defaultOpcServer,
            string defaultNamespace,
            string defaultTagGroup)
        {
            DefaultOpcServer = string.IsNullOrWhiteSpace(defaultOpcServer) ? "Ignition OPC UA Server" : defaultOpcServer;
            DefaultNamespace = string.IsNullOrWhiteSpace(defaultNamespace) ? "ns=1;s=" : defaultNamespace;
            DefaultTagGroup = string.IsNullOrWhiteSpace(defaultTagGroup) ? "default" : defaultTagGroup;
        }

        public string DefaultOpcServer { get; private set; }

        public string DefaultNamespace { get; private set; }

        public string DefaultTagGroup { get; private set; }
    }
}
