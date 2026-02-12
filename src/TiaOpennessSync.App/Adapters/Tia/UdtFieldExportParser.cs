using System;
using System.Collections.Generic;
using System.Globalization;
using System.Xml.Linq;
using TiaOpennessSync.App.Domain;

namespace TiaOpennessSync.App.Adapters.Tia
{
    internal static class UdtFieldExportParser
    {
        public static IReadOnlyList<UdtField> ParseFromFile(string exportPath)
        {
            var document = XDocument.Load(exportPath);
            var fields = new List<UdtField>();

            foreach (var element in document.Descendants())
            {
                if (!string.Equals(element.Name.LocalName, "Member", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var name = ReadAttribute(element, "Name");
                if (string.IsNullOrWhiteSpace(name))
                {
                    continue;
                }

                var dataType = ReadAttribute(element, "Datatype")
                    ?? ReadAttribute(element, "DataType")
                    ?? ReadAttribute(element, "Type")
                    ?? string.Empty;

                bool isArray;
                int? arrayLength;
                var normalized = NormalizeArrayDataType(dataType, out isArray, out arrayLength);

                fields.Add(new UdtField(name, normalized, isArray, arrayLength));
            }

            return fields;
        }

        private static string ReadAttribute(XElement element, string attributeName)
        {
            foreach (var attribute in element.Attributes())
            {
                if (string.Equals(attribute.Name.LocalName, attributeName, StringComparison.OrdinalIgnoreCase))
                {
                    return attribute.Value;
                }
            }

            return null;
        }

        private static string NormalizeArrayDataType(string rawDataType, out bool isArray, out int? arrayLength)
        {
            isArray = false;
            arrayLength = null;

            if (string.IsNullOrWhiteSpace(rawDataType))
            {
                return string.Empty;
            }

            var trimmed = rawDataType.Trim();
            var markerIndex = trimmed.IndexOf("of", StringComparison.OrdinalIgnoreCase);
            if (!trimmed.StartsWith("Array[", StringComparison.OrdinalIgnoreCase) || markerIndex < 0)
            {
                return trimmed;
            }

            isArray = true;
            var start = trimmed.IndexOf('[');
            var end = trimmed.IndexOf(']');
            if (start >= 0 && end > start)
            {
                var rangeText = trimmed.Substring(start + 1, end - start - 1);
                var parts = rangeText.Split(new[] { ".." }, StringSplitOptions.None);
                if (parts.Length == 2)
                {
                    int from;
                    int to;
                    if (int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out from)
                        && int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out to))
                    {
                        arrayLength = (to - from) + 1;
                    }
                }
            }

            return trimmed.Substring(markerIndex + 2).Trim();
        }
    }
}
