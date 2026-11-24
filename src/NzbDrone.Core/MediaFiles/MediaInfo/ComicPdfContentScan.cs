using System;
using System.Collections.Generic;
using System.Linq;
using UglyToad.PdfPig.Tokens;

namespace NzbDrone.Core.MediaFiles.MediaInfo
{
    public sealed class ComicPdfContentScan
    {
        public const int MaxStreamsPerPage = 256;
        private const long MaxContentBytesPerPage = 8 * 1024 * 1024;
        private const long MaxColorSpaceStreamBytes = 1024 * 1024;
        private const long MaxJbig2GlobalsBytes = 1024 * 1024;
        private const int MaxResourceVisits = 1_000_000;
        private const int MaxFormDepth = 8;
        private const long MaxDecodedBytesPerDocument = 2048L * 1024 * 1024;

        private readonly Func<IToken, IToken> _resolve;
        private readonly IComicPdfStreamDecoder _decoder;
        private readonly IComicPdfTokenizer _tokenizer;
        private readonly HashSet<DictionaryToken> _checkedResources = new(ReferenceEqualityComparer.Instance);
        private readonly HashSet<IToken> _checkedColorSpaces = new(ReferenceEqualityComparer.Instance);
        private readonly HashSet<StreamToken> _checkedMasks = new(ReferenceEqualityComparer.Instance);
        private readonly Dictionary<ContentContext, long> _costs = new(new ContextComparer());
        private long _budget = MaxContentBytesPerPage;
        private long _operations;
        private int _visits;
        private long _documentBudget = MaxDecodedBytesPerDocument;

        public ComicPdfContentScan(Func<IToken, IToken> resolve, IComicPdfStreamDecoder decoder, IComicPdfTokenizer tokenizer)
        {
            _resolve = resolve;
            _decoder = decoder;
            _tokenizer = tokenizer;
        }

        public void StartPage()
        {
            _costs.Clear();
            _budget = MaxContentBytesPerPage;
            _operations = 0;
        }

        public long GetCost(StreamToken stream, DictionaryToken resources, HashSet<StreamToken> calling)
        {
            if (calling.Count >= MaxFormDepth || calling.Contains(stream))
            {
                return -1;
            }

            if (_costs.TryGetValue(new ContentContext(stream, resources), out var known))
            {
                return Add(known);
            }

            if (_costs.Count >= MaxStreamsPerPage)
            {
                return -1;
            }

            calling.Add(stream);

            if (!AreResourcesSafe(resources))
            {
                return -1;
            }

            var data = _decoder.Decode(stream, Math.Min(_budget, _documentBudget));

            if (data == null)
            {
                return -1;
            }

            _budget -= data.Length;
            _documentBudget -= data.Length;

            var (tokens, invocations) = _tokenizer.Tokenize(data);

            if (tokens < 0)
            {
                return -1;
            }

            var cost = tokens;

            foreach (var name in invocations)
            {
                if (GetXObject(resources, name) is not StreamToken form ||
                    !form.StreamDictionary.TryGet(NameToken.Create("Subtype"), out var subtype) ||
                    _resolve(subtype) is not NameToken { Data: "Form" })
                {
                    continue;
                }

                var formResources = form.StreamDictionary.TryGet(NameToken.Create("Resources"), out var own) && _resolve(own) is DictionaryToken nested ? nested : resources;
                var formCost = GetCost(form, formResources, calling);

                if (formCost < 0)
                {
                    return -1;
                }

                cost += formCost;
            }

            calling.Remove(stream);
            _costs[new ContentContext(stream, resources)] = cost;

            return Add(cost);
        }

        private long Add(long cost)
        {
            _operations += cost;

            return _operations > ComicPdfTokenizer.MaxOperations * 10L ? -1 : cost;
        }

        private sealed class ContextComparer : IEqualityComparer<ContentContext>
        {
            public bool Equals(ContentContext x, ContentContext y)
            {
                return ReferenceEquals(x.Stream, y.Stream) && ReferenceEquals(x.Resources, y.Resources);
            }

            public int GetHashCode(ContentContext context)
            {
                return HashCode.Combine(System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(context.Stream), context.Resources == null ? 0 : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(context.Resources));
            }
        }

        private bool AreResourcesSafe(DictionaryToken resources)
        {
            if (resources == null || !_checkedResources.Add(resources))
            {
                return true;
            }

            if (resources.TryGet(NameToken.Create("ColorSpace"), out var colorSpaces) &&
                _resolve(colorSpaces) is DictionaryToken colorSpaceDictionary &&
                !colorSpaceDictionary.Data.Values.All(c => IsColorSpaceSafe(c, 0)))
            {
                return false;
            }

            if (!resources.TryGet(NameToken.Create("XObject"), out var xobjects) || _resolve(xobjects) is not DictionaryToken xobjectDictionary)
            {
                return true;
            }

            foreach (var value in xobjectDictionary.Data.Values)
            {
                if (++_visits > MaxResourceVisits)
                {
                    return false;
                }

                if (_resolve(value) is not StreamToken { StreamDictionary: var image } ||
                    !image.TryGet(NameToken.Create("Subtype"), out var subtype) ||
                    _resolve(subtype) is not NameToken { Data: "Image" })
                {
                    continue;
                }

                if ((image.TryGet(NameToken.Create("ColorSpace"), out var colorSpace) && !IsColorSpaceSafe(colorSpace, 0)) ||
                    (image.TryGet(NameToken.Create("SMask"), out var softMask) && _resolve(softMask) is StreamToken softMaskStream && !IsMaskSafe(softMaskStream)) ||
                    (image.TryGet(NameToken.Create("Mask"), out var mask) && _resolve(mask) is StreamToken maskStream && !IsMaskSafe(maskStream)))
                {
                    return false;
                }
            }

            return true;
        }

        private bool IsColorSpaceSafe(IToken token, int depth)
        {
            if (++_visits > MaxResourceVisits)
            {
                return false;
            }

            var resolved = _resolve(token);

            if (resolved is StreamToken or ArrayToken or DictionaryToken && !_checkedColorSpaces.Add(resolved))
            {
                return true;
            }

            switch (resolved)
            {
                case StreamToken stream:
                    var decoded = _decoder.Decode(stream, Math.Min(MaxColorSpaceStreamBytes, _documentBudget), true);
                    _documentBudget -= decoded?.Length ?? 0;
                    return decoded != null;
                case ArrayToken array:
                    return depth < 4 && array.Data.All(t => IsColorSpaceSafe(t, depth + 1));
                case DictionaryToken dictionary:
                    return depth < 4 && dictionary.Data.Values.All(t => IsColorSpaceSafe(t, depth + 1));
                default:
                    return true;
            }
        }

        private bool IsMaskSafe(StreamToken mask)
        {
            if (!_checkedMasks.Add(mask))
            {
                return true;
            }

            var dictionary = mask.StreamDictionary;

            int Get(string key, int fallback) => dictionary.TryGet(NameToken.Create(key), out var value) && _resolve(value) is NumericToken number ? number.Int : fallback;

            var width = Get("Width", 0);
            var height = Get("Height", 0);

            if (width <= 0 || height <= 0 || (long)width * height > ComicImageReader.MaxImagePixels || !_decoder.HasBoundedPredictor(dictionary) || _decoder.HasAbbreviatedFilterKeys(dictionary))
            {
                return false;
            }

            var bits = Get("BitsPerComponent", 8);

            if (bits is not (1 or 2 or 4 or 8 or 16))
            {
                return false;
            }

            var expected = Math.Min(ComicImageReader.MaxImageBytes, ((((long)width * bits) + 7) / 8 * height) + height + 1024);
            var filters = ComicPdfFilter.GetFilters(dictionary, _resolve);

            return filters.Count switch
            {
                0 => mask.Data.Length <= expected,
                1 => ComicPdfFilter.Classify(filters[0]) switch
                {
                    ComicPdfFilterKind.Flate => InflateCounted(mask.Data.ToArray(), expected),
                    ComicPdfFilterKind.Opaque => mask.Data.Length <= ComicImageReader.MaxImageBytes && IsJbig2GlobalsBounded(dictionary),
                    _ => false
                },
                _ => false
            };
        }

        private bool IsJbig2GlobalsBounded(DictionaryToken dictionary)
        {
            if (!dictionary.TryGet(NameToken.DecodeParms, out var parameters) ||
                (parameters is ArrayToken { Length: 1 } array ? array[0] : parameters) is not DictionaryToken values ||
                !values.TryGet(NameToken.Create("JBIG2Globals"), out var globals))
            {
                return true;
            }

            return _resolve(globals) is StreamToken stream && stream.Data.Length <= MaxJbig2GlobalsBytes;
        }

        private bool InflateCounted(byte[] raw, long expected)
        {
            var decoded = _decoder.Inflate(raw, Math.Min(expected, _documentBudget));
            _documentBudget -= decoded?.Length ?? 0;

            return decoded != null;
        }

        private IToken GetXObject(DictionaryToken resources, string name)
        {
            if (resources == null ||
                !resources.TryGet(NameToken.Create("XObject"), out var xobjects) ||
                _resolve(xobjects) is not DictionaryToken dictionary ||
                !dictionary.TryGet(NameToken.Create(name), out var xobject))
            {
                return null;
            }

            return _resolve(xobject);
        }

        private readonly record struct ContentContext(StreamToken Stream, DictionaryToken Resources);
    }
}
