using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Graphics.Colors;
using UglyToad.PdfPig.Tokens;

namespace NzbDrone.Core.MediaFiles.MediaInfo
{
    public static class ComicPdfLayout
    {
        private const double RasterPageCoverage = 0.5;
        private const double MainImageShare = 0.1;
        private const double VectorArtCoverage = 0.25;
        private const double MinimumArtSize = 2;
        private const int CoverageGrid = 128;
        private const double PageEdgeTolerance = 0.01;
        private const int MaxOperations = 100_000;
        private const int MaxStateDepth = 128;
        private const int MaxPlacedImages = 1_000;
        private const int MaxCoverageShapes = 10_000;
        private const int MaxImageSide = 30_000;
        private const int MaxPageTreeNodes = 20_000;
        private const int MaxOperandNesting = 64;
        private const int MaxFormDepth = 8;
        private const int MaxStreamsPerPage = 256;
        private const long MaxContentBytesPerPage = 8 * 1024 * 1024;
        private const long MaxCompressedStreamBytes = 16 * 1024 * 1024;
        private const long MaxColorSpaceStreamBytes = 1024 * 1024;
        private const long MaxJbig2GlobalsBytes = 1024 * 1024;
        private const int MaxResourceVisits = 1_000_000;
        private const long MaxDecodedBytesPerDocument = 2048L * 1024 * 1024;

        public static bool IsDocumentSafe(PdfDocument document)
        {
            IToken Resolve(IToken token) => token is IndirectReferenceToken reference ? document.Structure.GetObject(reference.Data).Data : token;

            if (!document.Structure.Catalog.CatalogDictionary.TryGet(NameToken.Create("Pages"), out var root))
            {
                return false;
            }

            var scan = new ContentScan(Resolve);
            var pending = new Stack<PageTreeNode>();
            var visited = new HashSet<IndirectReference>();
            var nodes = 0;
            pending.Push(new PageTreeNode(root, 0, null));

            while (pending.Count > 0)
            {
                var (token, depth, inherited) = pending.Pop();

                if (token is IndirectReferenceToken reference && !visited.Add(reference.Data))
                {
                    return false;
                }

                if (++nodes > MaxPageTreeNodes || depth > 64 || Resolve(token) is not DictionaryToken node)
                {
                    return false;
                }

                var resources = node.TryGet(NameToken.Create("Resources"), out var own) && Resolve(own) is DictionaryToken ownResources ? ownResources : inherited;

                if (node.TryGet(NameToken.Create("Kids"), out var kids))
                {
                    if (Resolve(kids) is not ArrayToken array)
                    {
                        return false;
                    }

                    foreach (var kid in array.Data)
                    {
                        pending.Push(new PageTreeNode(kid, depth + 1, resources));
                    }
                }
                else if (!IsPageContentSafe(node, resources, Resolve, scan))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsPageContentSafe(DictionaryToken page, DictionaryToken resources, Func<IToken, IToken> resolve, ContentScan scan)
        {
            var streams = new List<StreamToken>();

            if (page.TryGet(NameToken.Create("Contents"), out var contents))
            {
                switch (resolve(contents))
                {
                    case StreamToken stream:
                        streams.Add(stream);
                        break;
                    case ArrayToken array:
                        streams.AddRange(array.Data.Select(resolve).OfType<StreamToken>());
                        break;
                }
            }

            if (streams.Count > MaxStreamsPerPage)
            {
                return false;
            }

            scan.StartPage();

            foreach (var stream in streams)
            {
                if (scan.GetCost(stream, resources, new HashSet<StreamToken>(ReferenceEqualityComparer.Instance)) < 0)
                {
                    return false;
                }
            }

            return true;
        }

        private sealed class ContentScan
        {
            private readonly Func<IToken, IToken> _resolve;
            private readonly HashSet<DictionaryToken> _checkedResources = new(ReferenceEqualityComparer.Instance);
            private readonly HashSet<IToken> _checkedColorSpaces = new(ReferenceEqualityComparer.Instance);
            private readonly HashSet<StreamToken> _checkedMasks = new(ReferenceEqualityComparer.Instance);
            private readonly Dictionary<ContentContext, long> _costs = new(new ContextComparer());
            private long _budget = MaxContentBytesPerPage;
            private long _operations;
            private int _visits;
            private long _documentBudget = MaxDecodedBytesPerDocument;

            public ContentScan(Func<IToken, IToken> resolve)
            {
                _resolve = resolve;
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

                var data = DecodeContent(stream, Math.Min(_budget, _documentBudget));

                if (data == null)
                {
                    return -1;
                }

                _budget -= data.Length;
                _documentBudget -= data.Length;

                var (tokens, invocations) = Tokenize(data);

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

                return _operations > MaxOperations * 10L ? -1 : cost;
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
                        var decoded = DecodeContent(stream, Math.Min(MaxColorSpaceStreamBytes, _documentBudget), true);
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

                if (width <= 0 || height <= 0 || (long)width * height > ComicImageReader.MaxImagePixels || !HasBoundedPredictor(dictionary) || HasAbbreviatedFilterKeys(dictionary))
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
                var decoded = Inflate(raw, Math.Min(expected, _documentBudget));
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
        }

        private static PdfTokenization Tokenize(byte[] content)
        {
            var invocations = new List<string>();
            string lastName = null;
            long tokens = 0;
            var depth = 0;
            var nesting = 0;
            var i = 0;

            while (i < content.Length)
            {
                var b = content[i];

                if (IsWhitespace(b))
                {
                    i++;
                }
                else if (b == '%')
                {
                    while (i < content.Length && content[i] != '\n' && content[i] != '\r')
                    {
                        i++;
                    }
                }
                else if (b == '(')
                {
                    var end = SkipString(content, i);
                    tokens += end - i;
                    i = end;
                }
                else if ((b == '<' && i + 1 < content.Length && content[i + 1] == '<') || b == '[')
                {
                    if (++nesting > MaxOperandNesting)
                    {
                        return new PdfTokenization(-1, null);
                    }

                    i += b == '[' ? 1 : 2;
                }
                else if ((b == '>' && i + 1 < content.Length && content[i + 1] == '>') || b == ']')
                {
                    nesting = Math.Max(nesting - 1, 0);
                    i += b == ']' ? 1 : 2;
                }
                else if (b == '<')
                {
                    var start = i;

                    while (i < content.Length && content[i] != '>')
                    {
                        i++;
                    }

                    tokens += (i - start) / 2;
                    i++;
                }
                else if (b is (byte)'{' or (byte)'}' or (byte)')' or (byte)'>')
                {
                    i++;
                }
                else
                {
                    var start = i;
                    i++;

                    while (i < content.Length && !IsWhitespace(content[i]) && !IsDelimiter(content[i]))
                    {
                        i++;
                    }

                    var token = System.Text.Encoding.ASCII.GetString(content, start, i - start);
                    tokens++;

                    switch (token)
                    {
                        case "q":
                            if (++depth > MaxStateDepth)
                            {
                                return new PdfTokenization(-1, null);
                            }

                            break;
                        case "Q":
                            depth = Math.Max(depth - 1, 0);
                            break;
                        case "Do" when lastName != null:
                            invocations.Add(lastName);
                            break;
                        case "ID":
                            i = SkipInlineImage(content, i);
                            break;
                    }

                    lastName = token.StartsWith('/') ? DecodeName(token[1..]) : null;
                }
            }

            return new PdfTokenization(tokens, invocations);
        }

        private static string DecodeName(string name)
        {
            var decoded = new StringBuilder(name.Length);

            for (var i = 0; i < name.Length; i++)
            {
                if (name[i] == '#' && i + 2 < name.Length && Uri.IsHexDigit(name[i + 1]) && Uri.IsHexDigit(name[i + 2]))
                {
                    decoded.Append((char)Convert.ToByte(name.Substring(i + 1, 2), 16));
                    i += 2;
                }
                else
                {
                    decoded.Append(name[i]);
                }
            }

            return decoded.ToString();
        }

        private static int SkipString(byte[] content, int i)
        {
            var nesting = 0;

            for (; i < content.Length; i++)
            {
                switch (content[i])
                {
                    case (byte)'\\':
                        i++;
                        break;
                    case (byte)'(':
                        nesting++;
                        break;
                    case (byte)')' when --nesting == 0:
                        return i + 1;
                }
            }

            return i;
        }

        private static int SkipInlineImage(byte[] content, int i)
        {
            for (i++; i + 2 < content.Length; i++)
            {
                if (IsWhitespace(content[i - 1]) && content[i] == 'E' && content[i + 1] == 'I' && (i + 2 == content.Length || IsWhitespace(content[i + 2]) || IsDelimiter(content[i + 2])))
                {
                    return i + 2;
                }
            }

            return content.Length;
        }

        private static bool IsWhitespace(byte b)
        {
            return b is (byte)' ' or (byte)'\n' or (byte)'\r' or (byte)'\t' or (byte)'\f' or 0;
        }

        private static bool IsDelimiter(byte b)
        {
            return b is (byte)'(' or (byte)')' or (byte)'<' or (byte)'>' or (byte)'[' or (byte)']' or (byte)'{' or (byte)'}' or (byte)'/' or (byte)'%';
        }

        private static byte[] DecodeContent(StreamToken stream, long maxBytes, bool allowPredictor = false)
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

        private static byte[] Inflate(byte[] data, long maxBytes)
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

        public static ComicPageSampleModel SamplePage(Page page, out bool isVector)
        {
            var pageWidth = page.Width;
            var pageHeight = page.Height;
            var placed = GetPlacedImages(page);

            isVector = !CoversPage(placed.Select(i => i.Bounds), pageWidth, pageHeight, RasterPageCoverage) && HasPdfVectorArt(page, pageWidth, pageHeight);

            if (placed.Count == 0 || isVector)
            {
                return null;
            }

            var largest = placed.Max(i => i.Area);
            var main = placed.Where(i => i.Area >= largest * MainImageShare).ToList();
            var width = main.Max(i => i.Bounds.Right) - main.Min(i => i.Bounds.Left);
            var height = main.Max(i => i.Bounds.Top) - main.Min(i => i.Bounds.Bottom);

            return new ComicPageSampleModel
            {
                Width = (int)Math.Round(width * AreaWeightedUpperMedian(placed, i => i.DensityX)),
                Height = (int)Math.Round(height * AreaWeightedUpperMedian(placed, i => i.DensityY)),
                ImageFormat = "PDF",
                ColorProfile = GetColorProfile(placed.MaxBy(i => i.Area).BitsPerPixel)
            };
        }

        public static (byte[] Data, string Extension)? GetLosslessPageImage(Page page, Func<IToken, IToken> resolve)
        {
            var images = page.GetImages().ToList();

            if (images.Count != 1 ||
                page.Operations.Count > MaxOperations ||
                page.Rotation.Value != 0 ||
                !IsPlainPlacement(page, resolve) ||
                HasAnnotations(page, resolve) ||
                page.Paths.Any(p => !p.IsClipping && (p.IsFilled || p.IsStroked)) ||
                page.Paths.Any(p => p.IsClipping && !IsRectangleCovering(p, images[0].Bounds)) ||
                page.Letters.Any(l => l.RenderingMode != TextRenderingMode.Neither))
            {
                return null;
            }

            var image = images[0];

            if (image.WidthInSamples <= 0 ||
                image.HeightInSamples <= 0 ||
                image.WidthInSamples > MaxImageSide ||
                image.HeightInSamples > MaxImageSide ||
                (long)image.WidthInSamples * image.HeightInSamples > ComicImageReader.MaxImagePixels ||
                image.RawMemory.Length > ComicImageReader.MaxImageBytes ||
                image.IsImageMask ||
                image.IsInlineImage ||
                image.MaskImage != null ||
                image.Decode?.Count > 0 ||
                image.ImageDictionary.ContainsKey(NameToken.Mask) ||
                image.ImageDictionary.ContainsKey(NameToken.Smask) ||
                !FillsPage(image.Bounds, page.Width, page.Height))
            {
                return null;
            }

            if (IsJpeg(image))
            {
                var data = image.RawMemory.ToArray();

                return IsPlainJpegColorSpace(image) && data.Length > 2 && data[0] == 0xFF && data[1] == 0xD8 ? (data, ".jpg") : null;
            }

            return IsPlainPngColorSpace(image) && IsImageDataBounded(image) && image.TryGetPng(out var png) ? (png, ".png") : null;
        }

        private static bool IsImageDataBounded(IPdfImage image)
        {
            var rowBytes = (((long)image.WidthInSamples * GetPdfColorComponents(image) * image.BitsPerComponent) + 7) / 8;

            if (image.BitsPerComponent is not (1 or 2 or 4 or 8 or 16))
            {
                return false;
            }

            var expected = Math.Min(ComicImageReader.MaxImageBytes, ((rowBytes + 1) * image.HeightInSamples) + 1024);
            var filters = ComicPdfFilter.GetFilters(image.ImageDictionary);
            var data = image.RawMemory.ToArray();

            if (HasAbbreviatedFilterKeys(image.ImageDictionary) || !HasPlainPredictor(image, rowBytes))
            {
                return false;
            }

            return filters.Count switch
            {
                0 => data.Length <= expected,
                1 when ComicPdfFilter.Classify(filters[0]) == ComicPdfFilterKind.Flate => Inflate(data, expected) != null,
                _ => false
            };
        }

        private static bool HasBoundedPredictor(DictionaryToken dictionary)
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
                    Get("Columns", 1) is > 0 and <= MaxImageSide &&
                    Get("Colors", 1) is > 0 and <= 32 &&
                    Get("BitsPerComponent", 8) is 1 or 2 or 4 or 8 or 16);
        }

        private static bool HasAbbreviatedFilterKeys(DictionaryToken dictionary)
        {
            return dictionary.ContainsKey(NameToken.Create("F")) || dictionary.ContainsKey(NameToken.Create("DP"));
        }

        private static bool HasPlainPredictor(IPdfImage image, long rowBytes)
        {
            var hasParameters = image.ImageDictionary.TryGet(NameToken.DecodeParms, out var parameters);

            if (!hasParameters || parameters is NullToken)
            {
                return true;
            }

            if ((parameters is ArrayToken { Length: 1 } array ? array[0] : parameters) is not DictionaryToken dictionary)
            {
                return false;
            }

            int Get(string key, int fallback) => dictionary.TryGet(NameToken.Create(key), out var value) ? value is NumericToken number ? number.Int : -1 : fallback;

            var predictor = Get("Predictor", 1);

            return predictor == 1 ||
                   (predictor is 2 or (>= 10 and <= 15) &&
                    Get("Columns", 1) == image.WidthInSamples &&
                    Get("Colors", 1) == GetPdfColorComponents(image) &&
                    Get("BitsPerComponent", 8) == image.BitsPerComponent &&
                    rowBytes > 0);
        }

        private static bool IsPlainPlacement(Page page, Func<IToken, IToken> resolve)
        {
            var matrix = new PageTransform(1.0, 0.0, 0.0, 1.0);
            var stack = new Stack<PageTransform>();
            var placements = 0;

            foreach (var operation in page.Operations)
            {
                switch (operation)
                {
                    case UglyToad.PdfPig.Graphics.Operations.SpecialGraphicsState.Push:
                        if (stack.Count >= MaxStateDepth)
                        {
                            return false;
                        }

                        stack.Push(matrix);
                        break;
                    case UglyToad.PdfPig.Graphics.Operations.SpecialGraphicsState.Pop:
                        matrix = stack.Count > 0 ? stack.Pop() : matrix;
                        break;
                    case UglyToad.PdfPig.Graphics.Operations.SpecialGraphicsState.ModifyCurrentTransformationMatrix cm:
                        var a = Convert.ToDouble(cm.Value[0]);
                        var b = Convert.ToDouble(cm.Value[1]);
                        var c = Convert.ToDouble(cm.Value[2]);
                        var d = Convert.ToDouble(cm.Value[3]);
                        matrix = new PageTransform((a * matrix.A) + (b * matrix.C), (a * matrix.B) + (b * matrix.D), (c * matrix.A) + (d * matrix.C), (c * matrix.B) + (d * matrix.D));
                        break;
                    case UglyToad.PdfPig.Graphics.Operations.InvokeNamedXObject invoke:
                        placements++;

                        if (matrix.A <= 0 || matrix.D <= 0 || Math.Abs(matrix.B) > 1e-6 || Math.Abs(matrix.C) > 1e-6 ||
                            GetResource(page, resolve, "XObject", invoke.Name) is not StreamToken { StreamDictionary: var xobject } ||
                            !xobject.TryGet(NameToken.Create("Subtype"), out var subtype) ||
                            resolve(subtype) is not NameToken { Data: "Image" })
                        {
                            return false;
                        }

                        break;
                    case UglyToad.PdfPig.Graphics.Operations.SpecialGraphicsState.SetGraphicsStateParametersFromDictionary state:
                        if (GetResource(page, resolve, "ExtGState", state.Name) is not DictionaryToken parameters || !IsNeutralGraphicsState(parameters, resolve))
                        {
                            return false;
                        }

                        break;
                    case UglyToad.PdfPig.Graphics.Operations.InlineImages.BeginInlineImage:
                    case UglyToad.PdfPig.Graphics.Operations.PaintShading:
                        return false;
                }
            }

            return placements == 1;
        }

        private static bool HasAnnotations(Page page, Func<IToken, IToken> resolve)
        {
            return page.Dictionary.TryGet(NameToken.Create("Annots"), out var annotations) &&
                   resolve(annotations) is not ArrayToken { Length: 0 };
        }

        private static IToken GetResource(Page page, Func<IToken, IToken> resolve, string category, NameToken name)
        {
            if (!page.Dictionary.TryGet(NameToken.Create("Resources"), out var resources) ||
                resolve(resources) is not DictionaryToken resourceDictionary ||
                !resourceDictionary.TryGet(NameToken.Create(category), out var entries) ||
                resolve(entries) is not DictionaryToken entryDictionary ||
                !entryDictionary.TryGet(name, out var entry))
            {
                return null;
            }

            return resolve(entry);
        }

        private static bool IsNeutralGraphicsState(DictionaryToken parameters, Func<IToken, IToken> resolve)
        {
            foreach (var (key, value) in parameters.Data)
            {
                var neutral = key switch
                {
                    "CA" or "ca" => resolve(value) is NumericToken { Double: >= 1 },
                    "SMask" => resolve(value) is NameToken { Data: "None" },
                    "BM" => resolve(value) is NameToken { Data: "Normal" or "Compatible" },
                    "Type" or "RI" or "OP" or "op" or "OPM" or "SA" or "FL" or "SM" or "AIS" or "TK" or "LW" or "LC" or "LJ" or "ML" or "D" => true,
                    _ => false
                };

                if (!neutral)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsRectangleCovering(UglyToad.PdfPig.Graphics.PdfPath clip, PdfRectangle bounds)
        {
            if (clip.Count != 1 || !clip[0].IsDrawnAsRectangle || clip[0].GetDrawnRectangle() is not { } rectangle ||
                Math.Abs(Math.Sin(2 * rectangle.Rotation * Math.PI / 180)) > 1e-6)
            {
                return false;
            }

            var corners = new[] { rectangle.BottomLeft, rectangle.BottomRight, rectangle.TopLeft, rectangle.TopRight };

            return corners.Min(c => c.X) <= bounds.Left + 1 &&
                   corners.Min(c => c.Y) <= bounds.Bottom + 1 &&
                   corners.Max(c => c.X) >= bounds.Right - 1 &&
                   corners.Max(c => c.Y) >= bounds.Top - 1;
        }

        private static bool FillsPage(PdfRectangle bounds, double pageWidth, double pageHeight)
        {
            var toleranceX = pageWidth * PageEdgeTolerance;
            var toleranceY = pageHeight * PageEdgeTolerance;

            return Math.Abs(bounds.Left) <= toleranceX &&
                   Math.Abs(bounds.Bottom) <= toleranceY &&
                   Math.Abs(bounds.Right - pageWidth) <= toleranceX &&
                   Math.Abs(bounds.Top - pageHeight) <= toleranceY;
        }

        private static bool IsPlainJpegColorSpace(IPdfImage image)
        {
            if (image.ImageDictionary.ContainsKey(NameToken.DecodeParms))
            {
                return false;
            }

            return image.ColorSpaceDetails?.Type is ColorSpace.DeviceGray or ColorSpace.DeviceRGB;
        }

        private static bool IsPlainPngColorSpace(IPdfImage image)
        {
            var details = image.ColorSpaceDetails;

            if (image.BitsPerComponent > 8 || details == null)
            {
                return false;
            }

            return details.Type is ColorSpace.DeviceGray or ColorSpace.DeviceRGB ||
                   (details is IndexedColorSpaceDetails indexed && indexed.BaseColorSpace?.Type is ColorSpace.DeviceGray or ColorSpace.DeviceRGB);
        }

        private static bool IsJpeg(IPdfImage image)
        {
            if (!image.ImageDictionary.TryGet(NameToken.Filter, out var filter))
            {
                return false;
            }

            return filter switch
            {
                NameToken name => name.Data == "DCTDecode",
                ArrayToken { Length: 1 } array => array[0] is NameToken { Data: "DCTDecode" },
                _ => false
            };
        }

        private static List<PdfPlacedImage> GetPlacedImages(Page page)
        {
            var pageWidth = page.Width;
            var pageHeight = page.Height;
            var placed = new List<PdfPlacedImage>();

            foreach (var image in page.GetImages().Take(MaxPlacedImages))
            {
                var bounds = ClampToPage(image.Bounds, pageWidth, pageHeight);
                var area = bounds.Width * bounds.Height;

                if (area <= 0 || image.Bounds.Area <= 0 || image.WidthInSamples <= 1 || image.HeightInSamples <= 1)
                {
                    continue;
                }

                var bpp = image.BitsPerComponent * (image.IsImageMask ? 1 : GetPdfColorComponents(image));
                var swapsAxis = Math.Abs(Math.Sin(image.Bounds.Rotation * Math.PI / 180)) > Math.Abs(Math.Cos(image.Bounds.Rotation * Math.PI / 180));
                var densityX = image.WidthInSamples / Math.Abs(image.Bounds.Width);
                var densityY = image.HeightInSamples / Math.Abs(image.Bounds.Height);
                placed.Add(swapsAxis ? new PdfPlacedImage(image, bounds, area, densityY, densityX, bpp) : new PdfPlacedImage(image, bounds, area, densityX, densityY, bpp));
            }

            return placed;
        }

        private static PdfRectangle ClampToPage(PdfRectangle bounds, double pageWidth, double pageHeight)
        {
            var corners = new[] { bounds.BottomLeft, bounds.BottomRight, bounds.TopLeft, bounds.TopRight };
            var left = Math.Max(0, corners.Min(c => c.X));
            var right = Math.Min(pageWidth, corners.Max(c => c.X));
            var bottom = Math.Max(0, corners.Min(c => c.Y));
            var top = Math.Min(pageHeight, corners.Max(c => c.Y));

            return new PdfRectangle(left, bottom, Math.Max(left, right), Math.Max(bottom, top));
        }

        private static bool CoversPage(IEnumerable<PdfRectangle> rectangles, double pageWidth, double pageHeight, double share)
        {
            var grid = new bool[CoverageGrid, CoverageGrid];
            var needed = (int)Math.Ceiling(share * CoverageGrid * CoverageGrid);
            var covered = 0;

            foreach (var rectangle in rectangles.Take(MaxCoverageShapes))
            {
                var (left, right) = GetCoveredCells(rectangle.Left, rectangle.Right, pageWidth);
                var (bottom, top) = GetCoveredCells(rectangle.Bottom, rectangle.Top, pageHeight);

                for (var x = left; x < right; x++)
                {
                    for (var y = bottom; y < top; y++)
                    {
                        if (!grid[x, y])
                        {
                            grid[x, y] = true;

                            if (++covered >= needed)
                            {
                                return true;
                            }
                        }
                    }
                }
            }

            return false;
        }

        private static CellRange GetCoveredCells(double start, double end, double size)
        {
            var first = (int)Math.Ceiling((start * CoverageGrid / size) - 0.5);
            var last = (int)Math.Ceiling((end * CoverageGrid / size) - 0.5);

            return new CellRange(Math.Clamp(first, 0, CoverageGrid), Math.Clamp(last, 0, CoverageGrid));
        }

        private static bool HasPdfVectorArt(Page page, double pageWidth, double pageHeight)
        {
            var art = page.Paths
                .Where(p => !p.IsClipping && ((p.IsStroked && !IsWhite(p.StrokeColor)) || (p.IsFilled && !IsWhite(p.FillColor))))
                .Select(p => p.GetBoundingRectangle())
                .Where(r => r.HasValue)
                .Select(r => ClampToPage(r.Value, pageWidth, pageHeight))
                .Where(r => r.Width >= MinimumArtSize && r.Height >= MinimumArtSize);

            return CoversPage(art, pageWidth, pageHeight, VectorArtCoverage);
        }

        private static bool IsWhite(IColor color)
        {
            if (color == null || color is PatternColor)
            {
                return false;
            }

            var (r, g, b) = color.ToRGBValues();

            return r >= 0.98 && g >= 0.98 && b >= 0.98;
        }

        private static double AreaWeightedUpperMedian(List<PdfPlacedImage> images, Func<PdfPlacedImage, double> density)
        {
            var ordered = images.OrderBy(density).ToList();
            var half = ordered.Sum(i => i.Area) / 2;
            var sum = 0.0;

            foreach (var image in ordered)
            {
                sum += image.Area;

                if (sum > half)
                {
                    return density(image);
                }
            }

            return density(ordered[^1]);
        }

        private sealed record PdfPlacedImage(IPdfImage Image, PdfRectangle Bounds, double Area, double DensityX, double DensityY, int BitsPerPixel);

        private static int GetPdfColorComponents(IPdfImage img)
        {
            var colorSpace = img.ColorSpaceDetails?.Type.ToString();

            return colorSpace switch
            {
                "DeviceGray" or "CalGray" => 1,
                "DeviceCMYK" => 4,
                "Indexed" => 1,
                _ => 3
            };
        }

        private static ComicColorProfile GetColorProfile(int bpp)
        {
            return bpp <= 16 ? ComicColorProfile.Grayscale : ComicColorProfile.StandardRGB;
        }

        private readonly record struct ContentContext(StreamToken Stream, DictionaryToken Resources);

        private sealed record PageTransform(double A, double B, double C, double D);

        private sealed record CellRange(int Start, int End);

        private sealed record PageTreeNode(IToken Node, int Depth, DictionaryToken Resources);
    }
}
