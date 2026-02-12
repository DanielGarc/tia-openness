using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Web.Script.Serialization;
using TiaOpennessSync.App.Domain;

namespace TiaOpennessSync.App.Adapters.Ignition
{
    public sealed class IgnitionUdtJsonBuilder
    {
        private readonly IgnitionUdtJsonOptions options;

        public IgnitionUdtJsonBuilder(IgnitionUdtJsonOptions options)
        {
            this.options = options;
        }

        public string BuildJson(IReadOnlyList<TiaUdtType> udts)
        {
            var root = new FolderNode(string.Empty);

            if (udts != null)
            {
                foreach (var udt in udts)
                {
                    AddUdt(root, udt);
                }
            }

            var tags = root.ToIgnitionTags();
            return Serialize(tags);
        }

        private void AddUdt(FolderNode root, TiaUdtType udt)
        {
            var folderPath = SplitPath(udt.FolderPath);
            var current = root;

            foreach (var segment in folderPath)
            {
                current = current.GetOrAddFolder(ToSnakeCase(segment));
            }

            var versionFolder = ToSnakeCase(udt.Version);
            current = current.GetOrAddFolder(versionFolder);

            var udtName = ToSnakeCase(udt.Name);
            current.UpsertUdt(udtName, BuildUdtTag(udtName, udt.Fields));
        }

        private IgnitionTag BuildUdtTag(string udtName, IReadOnlyList<UdtField> fields)
        {
            var members = new List<IgnitionTag>();
            if (fields != null)
            {
                foreach (var field in fields)
                {
                    var tiaDataType = (field.DataType ?? string.Empty).Trim();
                    var mappedType = MapDataType(tiaDataType);
                    var tag = new IgnitionTag
                    {
                        Name = ToSnakeCase(field.Name),
                        TagType = "AtomicTag",
                        ValueSource = "opc",
                        DataType = mappedType,
                        OpcServer = "{opc_server}",
                        OpcItemPath = "{namespace}" + ToSnakeCase(field.Name),
                        TagGroup = "{tag_group}"
                    };

                    if (field.IsArray)
                    {
                        tag.Documentation = field.ArrayLength.HasValue
                            ? "array_length=" + field.ArrayLength.Value
                            : "array";
                    }

                    members.Add(tag);
                }
            }

            return new IgnitionTag
            {
                Name = udtName,
                TagType = "UdtType",
                Parameters = BuildUdtParameters(),
                Tags = members
            };
        }

        private Dictionary<string, IgnitionUdtParameter> BuildUdtParameters()
        {
            return new Dictionary<string, IgnitionUdtParameter>(StringComparer.Ordinal)
            {
                { "opc_server", new IgnitionUdtParameter("String", options.DefaultOpcServer) },
                { "namespace", new IgnitionUdtParameter("String", options.DefaultNamespace) },
                { "tag_group", new IgnitionUdtParameter("String", options.DefaultTagGroup) }
            };
        }

        private static string MapDataType(string tiaType)
        {
            var key = (tiaType ?? string.Empty).Trim().ToLowerInvariant();
            switch (key)
            {
                case "bool":
                    return "Boolean";
                case "byte":
                case "usint":
                case "sint":
                    return "Int1";
                case "int":
                case "uint":
                case "word":
                    return "Int2";
                case "dint":
                case "udint":
                case "dword":
                    return "Int4";
                case "lint":
                case "ulint":
                case "lword":
                    return "Int8";
                case "real":
                    return "Float4";
                case "lreal":
                    return "Float8";
                case "string":
                case "wstring":
                case "char":
                    return "String";
                case "date":
                case "time":
                case "tod":
                case "dtl":
                    return "DateTime";
                default:
                    return "Document";
            }
        }

        private static string[] SplitPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return new string[0];
            }

            var parts = path.Replace('\\', '/').Split('/');
            var cleaned = new List<string>();
            foreach (var part in parts)
            {
                if (!string.IsNullOrWhiteSpace(part))
                {
                    cleaned.Add(part.Trim());
                }
            }

            return cleaned.ToArray();
        }

        private static string ToSnakeCase(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return "unknown";
            }

            var sb = new StringBuilder();
            var source = value.Trim();
            var previousUnderscore = false;

            for (var i = 0; i < source.Length; i++)
            {
                var c = source[i];

                if (char.IsLetterOrDigit(c))
                {
                    var lower = char.ToLowerInvariant(c);
                    if (char.IsUpper(c) && i > 0 && !previousUnderscore && char.IsLetterOrDigit(source[i - 1]))
                    {
                        sb.Append('_');
                    }

                    sb.Append(lower);
                    previousUnderscore = false;
                }
                else
                {
                    if (!previousUnderscore)
                    {
                        sb.Append('_');
                        previousUnderscore = true;
                    }
                }
            }

            var result = sb.ToString().Trim('_');
            return string.IsNullOrWhiteSpace(result) ? "unknown" : result;
        }

        private static string Serialize(List<IgnitionTag> tags)
        {
            var root = new List<object>();
            foreach (var tag in tags)
            {
                root.Add(ToJsonObject(tag));
            }

            var serializer = new JavaScriptSerializer();
            return serializer.Serialize(root);
        }

        private static object ToJsonObject(IgnitionTag tag)
        {
            var obj = new Dictionary<string, object>(StringComparer.Ordinal);

            Add(obj, "name", tag.Name);
            Add(obj, "tagType", tag.TagType);
            Add(obj, "valueSource", tag.ValueSource);
            Add(obj, "dataType", tag.DataType);
            Add(obj, "opcServer", tag.OpcServer);
            Add(obj, "opcItemPath", tag.OpcItemPath);
            Add(obj, "tagGroup", tag.TagGroup);
            Add(obj, "documentation", tag.Documentation);

            if (tag.Parameters != null && tag.Parameters.Count > 0)
            {
                var parameters = new Dictionary<string, object>(StringComparer.Ordinal);
                foreach (var pair in tag.Parameters)
                {
                    parameters[pair.Key] = new Dictionary<string, object>(StringComparer.Ordinal)
                    {
                        { "dataType", pair.Value.DataType },
                        { "value", pair.Value.Value }
                    };
                }

                obj["parameters"] = parameters;
            }

            if (tag.Tags != null && tag.Tags.Count > 0)
            {
                var children = new List<object>(tag.Tags.Count);
                foreach (var child in tag.Tags)
                {
                    children.Add(ToJsonObject(child));
                }

                obj["tags"] = children;
            }

            return obj;
        }

        private static void Add(IDictionary<string, object> obj, string key, string value)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                obj[key] = value;
            }
        }

        private sealed class FolderNode
        {
            private readonly SortedDictionary<string, FolderNode> folders;
            private readonly SortedDictionary<string, IgnitionTag> udts;

            public FolderNode(string name)
            {
                Name = name;
                folders = new SortedDictionary<string, FolderNode>(StringComparer.Ordinal);
                udts = new SortedDictionary<string, IgnitionTag>(StringComparer.Ordinal);
            }

            public string Name { get; private set; }

            public FolderNode GetOrAddFolder(string name)
            {
                FolderNode folder;
                if (!folders.TryGetValue(name, out folder))
                {
                    folder = new FolderNode(name);
                    folders.Add(name, folder);
                }

                return folder;
            }

            public void UpsertUdt(string udtName, IgnitionTag udtTag)
            {
                udts[udtName] = udtTag;
            }

            public List<IgnitionTag> ToIgnitionTags()
            {
                var tags = new List<IgnitionTag>();

                foreach (var folder in folders.Values)
                {
                    tags.Add(new IgnitionTag
                    {
                        Name = folder.Name,
                        TagType = "Folder",
                        Tags = folder.ToIgnitionTags()
                    });
                }

                foreach (var udt in udts.Values)
                {
                    tags.Add(udt);
                }

                return tags;
            }
        }

        [DataContract]
        private sealed class IgnitionTag
        {
            [DataMember(Name = "name", EmitDefaultValue = false)]
            public string Name { get; set; }

            [DataMember(Name = "tagType", EmitDefaultValue = false)]
            public string TagType { get; set; }

            [DataMember(Name = "parameters", EmitDefaultValue = false)]
            public Dictionary<string, IgnitionUdtParameter> Parameters { get; set; }

            [DataMember(Name = "valueSource", EmitDefaultValue = false)]
            public string ValueSource { get; set; }

            [DataMember(Name = "dataType", EmitDefaultValue = false)]
            public string DataType { get; set; }

            [DataMember(Name = "opcServer", EmitDefaultValue = false)]
            public string OpcServer { get; set; }

            [DataMember(Name = "opcItemPath", EmitDefaultValue = false)]
            public string OpcItemPath { get; set; }

            [DataMember(Name = "tagGroup", EmitDefaultValue = false)]
            public string TagGroup { get; set; }

            [DataMember(Name = "documentation", EmitDefaultValue = false)]
            public string Documentation { get; set; }

            [DataMember(Name = "tags", EmitDefaultValue = false)]
            public List<IgnitionTag> Tags { get; set; }
        }

        [DataContract]
        private sealed class IgnitionUdtParameter
        {
            public IgnitionUdtParameter(string dataType, string value)
            {
                DataType = dataType;
                Value = value;
            }

            [DataMember(Name = "dataType", EmitDefaultValue = false)]
            public string DataType { get; set; }

            [DataMember(Name = "value", EmitDefaultValue = false)]
            public string Value { get; set; }
        }
    }
}
