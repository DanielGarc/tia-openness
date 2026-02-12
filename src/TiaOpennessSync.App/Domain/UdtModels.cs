using System.Collections.Generic;

namespace TiaOpennessSync.App.Domain
{
    public sealed class TiaUdtType
    {
        public TiaUdtType(string name, string version, string folderPath, IReadOnlyList<UdtField> fields)
        {
            Name = name;
            Version = version;
            FolderPath = folderPath;
            Fields = fields;
        }

        public string Name { get; }

        public string Version { get; }

        public string FolderPath { get; }

        public IReadOnlyList<UdtField> Fields { get; }
    }

    public sealed class UdtField
    {
        public UdtField(string name, string dataType, bool isArray = false, int? arrayLength = null)
        {
            Name = name;
            DataType = dataType;
            IsArray = isArray;
            ArrayLength = arrayLength;
        }

        public string Name { get; }

        public string DataType { get; }

        public bool IsArray { get; }

        public int? ArrayLength { get; }
    }
}
