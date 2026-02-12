namespace TiaOpennessSync.App.Adapters.Tia
{
    public sealed class SiemensOpennessReaderOptions
    {
        public SiemensOpennessReaderOptions(
            string libraryPath,
            bool withUserInterface,
            bool listTiaTypes)
        {
            LibraryPath = libraryPath;
            WithUserInterface = withUserInterface;
            ListTiaTypes = listTiaTypes;
        }

        public string LibraryPath { get; private set; }

        public bool WithUserInterface { get; private set; }

        public bool ListTiaTypes { get; private set; }
    }
}
