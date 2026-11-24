using UglyToad.PdfPig.Tokens;

namespace NzbDrone.Core.MediaFiles.MediaInfo
{
    public interface IComicPdfStreamDecoder
    {
        byte[] Decode(StreamToken stream, long maxBytes, bool allowPredictor = false);
        byte[] Inflate(byte[] data, long maxBytes);
        bool HasBoundedPredictor(DictionaryToken dictionary);
        bool HasAbbreviatedFilterKeys(DictionaryToken dictionary);
    }

    public class ComicPdfStreamDecoder : IComicPdfStreamDecoder
    {
        private const long MaxCompressedStreamBytes = 16 * 1024 * 1024;

        public byte[] Decode(StreamToken stream, long maxBytes, bool allowPredictor = false)
        {
            var raw = stream.Data.ToArray();

            if (raw.Length > MaxCompressedStreamBytes ||
                (stream.StreamDictionary.ContainsKey(NameToken.DecodeParms) && !(allowPredictor && HasBoundedPredictor(stream.StreamDictionary))) ||
                HasAbbreviatedFilterKeys(stream.StreamDictionary))
            {
                return null;
            }

            var filters = ComicPdfFilter.GetFilters(stream.StreamDictionary);
            var data = raw;

            if (filters.Count > 2)
            {
                return null;
            }

            for (var i = 0; i < filters.Count; i++)
            {
                switch (ComicPdfFilter.Classify(filters[i]))
                {
                    case ComicPdfFilterKind.Ascii85:
                        data = new UglyToad.PdfPig.Filters.Ascii85Filter().Decode(data, stream.StreamDictionary, UglyToad.PdfPig.Filters.DefaultFilterProvider.Instance, i).ToArray();
                        break;
                    case ComicPdfFilterKind.AsciiHex:
                        data = new UglyToad.PdfPig.Filters.AsciiHexDecodeFilter().Decode(data, stream.StreamDictionary, UglyToad.PdfPig.Filters.DefaultFilterProvider.Instance, i).ToArray();
                        break;
                    case ComicPdfFilterKind.Flate:
                        data = Inflate(data, maxBytes);
                        break;
                    default:
                        return null;
                }

                if (data == null)
                {
                    return null;
                }
            }

            return data.Length <= maxBytes ? data : null;
        }

        public byte[] Inflate(byte[] data, long maxBytes)
        {
            try
            {
                using var input = new System.IO.Compression.ZLibStream(new System.IO.MemoryStream(data), System.IO.Compression.CompressionMode.Decompress);
                using var output = new System.IO.MemoryStream();
                ArchiveLimits.Copy(input, output, 0, maxBytes);

                return output.ToArray();
            }
            catch (System.IO.InvalidDataException)
            {
                return null;
            }
        }

        public bool HasBoundedPredictor(DictionaryToken dictionary)
        {
            if (!dictionary.TryGet(NameToken.DecodeParms, out var parameters) || parameters is NullToken)
            {
                return true;
            }

            if ((parameters is ArrayToken { Length: 1 } array ? array[0] : parameters) is not DictionaryToken values)
            {
                return false;
            }

            int Get(string key, int fallback) => values.TryGet(NameToken.Create(key), out var value) ? value is NumericToken number ? number.Int : -1 : fallback;

            var predictor = Get("Predictor", 1);

            return predictor == 1 ||
                   (predictor is 2 or (>= 10 and <= 15) &&
                    Get("Columns", 1) is > 0 and <= ComicPdfImageInspector.MaxImageSide &&
                    Get("Colors", 1) is > 0 and <= 32 &&
                    Get("BitsPerComponent", 8) is 1 or 2 or 4 or 8 or 16);
        }

        public bool HasAbbreviatedFilterKeys(DictionaryToken dictionary)
        {
            return dictionary.ContainsKey(NameToken.Create("F")) || dictionary.ContainsKey(NameToken.Create("DP"));
        }
    }
}
