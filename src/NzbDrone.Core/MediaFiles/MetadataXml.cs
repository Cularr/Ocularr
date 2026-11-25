using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Indexers;

namespace NzbDrone.Core.MediaFiles
{
    public static class MetadataXml
    {
        private static readonly XmlReaderSettings ReaderSettings = new()
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersFromEntities = 0,
            MaxCharactersInDocument = 512 * 1024,
            IgnoreComments = true,
            IgnoreProcessingInstructions = true
        };

        public static XDocument Load(Stream stream)
        {
            var start = stream.CanSeek ? stream.Position : -1;

            try
            {
                using var reader = XmlReader.Create(stream, ReaderSettings);
                return XDocument.Load(reader);
            }
            catch (XmlException) when (start >= 0)
            {
                stream.Position = start;

                using var text = new StreamReader(stream, new UTF8Encoding(false), true, -1, true);
                using var reader = XmlReader.Create(text, ReaderSettings);
                return XDocument.Load(reader);
            }
        }

        public static XDocument Load(string xmlContent)
        {
            using var reader = XmlReader.Create(new StringReader(xmlContent), ReaderSettings);
            return XDocument.Load(reader);
        }

        public static string Write(XElement root, string indentChars)
        {
            foreach (var text in root.DescendantNodes().OfType<XText>())
            {
                text.Value = XmlCleaner.ReplaceUnicode(text.Value);
            }

            foreach (var attribute in root.DescendantsAndSelf().SelectMany(e => e.Attributes()))
            {
                attribute.Value = XmlCleaner.ReplaceUnicode(attribute.Value);
            }

            var doc = new XDocument(new XDeclaration("1.0", "utf-8", null), root);

            var settings = new XmlWriterSettings
            {
                Indent = true,
                IndentChars = indentChars,
                Encoding = new UTF8Encoding(false),
                OmitXmlDeclaration = false
            };

            using var buffer = new MemoryStream();

            using (var writer = XmlWriter.Create(buffer, settings))
            {
                doc.Save(writer);
            }

            return Encoding.UTF8.GetString(buffer.ToArray());
        }

        public static void WriteToStream(string xml, Stream stream)
        {
            var bytes = Encoding.UTF8.GetBytes(xml);
            stream.Write(bytes, 0, bytes.Length);
        }

        public static void AddElementIfNotEmpty(XElement parent, string elementName, string value)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                parent.Add(new XElement(elementName, value));
            }
        }

        public static string GetString(XElement parent, string elementName)
        {
            var value = parent.Element(elementName)?.Value?.Trim();
            return value.IsNullOrWhiteSpace() ? null : value;
        }

        public static int? GetInt(XElement parent, string elementName, bool allowFraction = true)
        {
            var stringValue = GetString(parent, elementName);

            if (stringValue == null)
            {
                return null;
            }

            if (!allowFraction)
            {
                return int.TryParse(stringValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var intValue) ? intValue : null;
            }

            if (!decimal.TryParse(stringValue, NumberStyles.Any, CultureInfo.InvariantCulture, out var decimalValue) || decimalValue != decimal.Truncate(decimalValue))
            {
                return null;
            }

            return decimalValue < int.MinValue || decimalValue > int.MaxValue ? null : (int)decimalValue;
        }
    }
}
