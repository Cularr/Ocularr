using System;
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.Indexers
{
    [TypeConverter(typeof(DownloadProtocolTypeConverter))]
    [System.Text.Json.Serialization.JsonConverter(typeof(DownloadProtocolJsonConverter))]
    [Newtonsoft.Json.JsonConverter(typeof(DownloadProtocolNewtonsoftConverter))]
    public readonly struct DownloadProtocol : IEquatable<DownloadProtocol>, IComparable<DownloadProtocol>
    {
        private const string UnknownName = "Unknown";

        private static readonly ConcurrentDictionary<string, string> KnownNames = new(StringComparer.OrdinalIgnoreCase);

        private readonly string _name;

        public static readonly DownloadProtocol Unknown;
        public static readonly DownloadProtocol Usenet = new("Usenet");
        public static readonly DownloadProtocol Torrent = new("Torrent");

        public DownloadProtocol(string name)
        {
            if (!IsValidName(name?.Trim()))
            {
                throw new ArgumentException($"'{name}' is not a valid download protocol name, use letters, digits, '-', '_' or '.' starting with a letter", nameof(name));
            }

            _name = name.Trim();
        }

        public string Name => _name ?? UnknownName;

        public string Id => Name.ToLowerInvariant();

        public static DownloadProtocol Parse(string value)
        {
            if (!TryParse(value, out var protocol))
            {
                throw new FormatException($"'{value}' is not a valid download protocol");
            }

            return protocol;
        }

        public static bool TryParse(string value, out DownloadProtocol protocol)
        {
            protocol = Unknown;

            if (value.IsNullOrWhiteSpace())
            {
                return false;
            }

            value = value.Trim();

            switch (value.ToLowerInvariant())
            {
                case "0":
                case "unknown":
                    protocol = Unknown;
                    return true;
                case "1":
                case "usenet":
                    protocol = Usenet;
                    return true;
                case "2":
                case "torrent":
                    protocol = Torrent;
                    return true;
            }

            if (!IsValidName(value))
            {
                return false;
            }

            protocol = new DownloadProtocol(KnownNames.TryGetValue(value, out var name) ? name : value);
            return true;
        }

        public static void RegisterName(DownloadProtocol protocol)
        {
            KnownNames[protocol.Name] = protocol.Name;
        }

        private static bool IsValidName(string name)
        {
            return name.IsNotNullOrWhiteSpace() &&
                   name.Length <= 100 &&
                   char.IsAsciiLetter(name[0]) &&
                   name.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.');
        }

        public bool Equals(DownloadProtocol other) => StringComparer.OrdinalIgnoreCase.Equals(Name, other.Name);

        public override bool Equals(object obj) => obj is DownloadProtocol other && Equals(other);

        public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(Name);

        public int CompareTo(DownloadProtocol other)
        {
            var rank = Rank().CompareTo(other.Rank());

            return rank != 0 ? rank : StringComparer.OrdinalIgnoreCase.Compare(Name, other.Name);
        }

        private int Rank()
        {
            if (Equals(Unknown))
            {
                return 0;
            }

            if (Equals(Usenet))
            {
                return 1;
            }

            return Equals(Torrent) ? 2 : 3;
        }

        public override string ToString() => Name;

        public static bool operator ==(DownloadProtocol left, DownloadProtocol right) => left.Equals(right);

        public static bool operator !=(DownloadProtocol left, DownloadProtocol right) => !left.Equals(right);
    }

    public class DownloadProtocolTypeConverter : TypeConverter
    {
        public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
        {
            return sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);
        }

        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
        {
            return value is string text ? DownloadProtocol.Parse(text) : base.ConvertFrom(context, culture, value);
        }
    }

    public class DownloadProtocolJsonConverter : System.Text.Json.Serialization.JsonConverter<DownloadProtocol>
    {
        public override DownloadProtocol Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var value = reader.TokenType switch
            {
                JsonTokenType.Number => reader.GetInt32().ToString(CultureInfo.InvariantCulture),
                JsonTokenType.String => reader.GetString(),
                _ => throw new JsonException($"Unexpected token {reader.TokenType} for download protocol")
            };

            return DownloadProtocol.TryParse(value, out var protocol) ? protocol : throw new JsonException($"'{value}' is not a valid download protocol");
        }

        public override void Write(Utf8JsonWriter writer, DownloadProtocol value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value.Id);
        }
    }

    public class DownloadProtocolNewtonsoftConverter : Newtonsoft.Json.JsonConverter<DownloadProtocol>
    {
        public override DownloadProtocol ReadJson(Newtonsoft.Json.JsonReader reader, Type objectType, DownloadProtocol existingValue, bool hasExistingValue, Newtonsoft.Json.JsonSerializer serializer)
        {
            var value = Convert.ToString(reader.Value, CultureInfo.InvariantCulture);

            return DownloadProtocol.TryParse(value, out var protocol) ? protocol : throw new Newtonsoft.Json.JsonSerializationException($"'{value}' is not a valid download protocol");
        }

        public override void WriteJson(Newtonsoft.Json.JsonWriter writer, DownloadProtocol value, Newtonsoft.Json.JsonSerializer serializer)
        {
            writer.WriteValue(value.Id);
        }
    }

    public enum DownloadProtocolKind
    {
        Usenet,
        Torrent,
        Web,
        Bridge,
        Other
    }

    public interface IDownloadProtocol
    {
        DownloadProtocol Protocol { get; }

        DownloadProtocolKind Kind => DownloadProtocolKind.Other;
    }

    public class UsenetDownloadProtocol : IDownloadProtocol
    {
        public DownloadProtocol Protocol => DownloadProtocol.Usenet;

        public DownloadProtocolKind Kind => DownloadProtocolKind.Usenet;
    }

    public class TorrentDownloadProtocol : IDownloadProtocol
    {
        public DownloadProtocol Protocol => DownloadProtocol.Torrent;

        public DownloadProtocolKind Kind => DownloadProtocolKind.Torrent;
    }
}
