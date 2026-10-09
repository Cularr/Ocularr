using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using VersOne.Epub;

namespace NzbDrone.Core.MediaFiles.MediaInfo
{
    public static partial class ComicEpubLayout
    {
        private const int RegexTimeoutMilliseconds = 1000;
        private const long MaxTotalTextBytes = 16 * 1024 * 1024;

        private static readonly HashSet<string> AllowedElements = new(StringComparer.OrdinalIgnoreCase)
        {
            "html", "head", "title", "meta", "link", "style", "body", "div", "span", "p", "section", "figure", "img", "svg", "image", "br"
        };

        public static List<EpubLocalByteContentFileRef> GetImagesInReadingOrder(IReadOnlyList<EpubLocalByteContentFileRef> images, List<EpubLocalTextContentFileRef> readingOrder, out int referencedCount)
        {
            referencedCount = 0;

            if (images == null || images.Count == 0)
            {
                return [];
            }

            var byPath = images.GroupBy(i => i.FilePath, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
            var ordered = new List<EpubLocalByteContentFileRef>();
            var budget = MaxTotalTextBytes;

            foreach (var document in readingOrder ?? [])
            {
                var folder = document.FilePath.Contains('/') ? document.FilePath[..document.FilePath.LastIndexOf('/')] : string.Empty;
                var documentImages = new HashSet<EpubLocalByteContentFileRef>();

                foreach (Match match in ImageSourceRegex().Matches(ReadText(document, ref budget)))
                {
                    var source = Uri.UnescapeDataString(match.Groups["src"].Value.Split('#', '?')[0]);

                    if (byPath.TryGetValue(ResolvePath(folder, source), out var image))
                    {
                        documentImages.Add(image);

                        if (!ordered.Contains(image))
                        {
                            ordered.Add(image);
                        }
                    }
                }

                referencedCount += documentImages.Count;
            }

            ordered.AddRange(images.Except(ordered));
            return ordered;
        }

        private static string ResolvePath(string folder, string source)
        {
            var parts = new List<string>();

            foreach (var part in (source.StartsWith('/') ? source : folder + "/" + source).Split('/'))
            {
                if (part == "..")
                {
                    if (parts.Count > 0)
                    {
                        parts.RemoveAt(parts.Count - 1);
                    }
                }
                else if (part.Length > 0 && part != ".")
                {
                    parts.Add(part);
                }
            }

            return string.Join('/', parts);
        }

        [GeneratedRegex(@"<(?:img|image)\b[^>]*?\s(?:src|xlink:href|href)\s*=\s*[""'](?<src>[^""']+)[""']", RegexOptions.IgnoreCase, RegexTimeoutMilliseconds)]
        private static partial Regex ImageSourceRegex();

        public static bool IsWithinLimits(string path, long maxBytes)
        {
            using var zip = ZipFile.OpenRead(path);

            if (zip.Entries.Count > ArchiveLimits.MaxEntries)
            {
                return false;
            }

            long total = 0;
            long text = 0;

            foreach (var entry in zip.Entries)
            {
                var isImage = MediaFileExtensions.ImageExtensions.Contains(Path.GetExtension(entry.FullName)) && HasImageSignature(entry);
                total += entry.Length;
                text += isImage ? 0 : entry.Length;

                if (entry.Length > (isImage ? ComicImageReader.MaxImageBytes : ArchiveLimits.MaxTextEntryBytes) || total > maxBytes || text > MaxTotalTextBytes)
                {
                    return false;
                }

                if (!isImage)
                {
                    using var stream = entry.Open();
                    ArchiveLimits.Copy(stream, Stream.Null, 0, entry.Length);
                }
            }

            return true;
        }

        private static string ReadText(EpubLocalTextContentFileRef file, ref long budget)
        {
            using var stream = file.GetContentStream();
            using var memory = LimitedRead.ToMemory(stream, Math.Min(ArchiveLimits.MaxTextEntryBytes, budget), file.FilePath);
            using var reader = new StreamReader(memory, System.Text.Encoding.UTF8, true);
            budget -= memory.Length;

            return reader.ReadToEnd();
        }

        private static bool HasImageSignature(ZipArchiveEntry entry)
        {
            using var stream = entry.Open();
            var header = new byte[12];
            var read = stream.ReadAtLeast(header, header.Length, false);

            return read >= 4 &&
                   ((header[0] == 0xFF && header[1] == 0xD8) ||
                    (header[0] == 0x89 && header[1] == 'P' && header[2] == 'N' && header[3] == 'G') ||
                    (header[0] == 'G' && header[1] == 'I' && header[2] == 'F') ||
                    (header[0] == 'B' && header[1] == 'M') ||
                    (read >= 12 && header[0] == 'R' && header[1] == 'I' && header[2] == 'F' && header[3] == 'F' && header[8] == 'W' && header[9] == 'E' && header[10] == 'B' && header[11] == 'P') ||
                    (read >= 12 && header[4] == 'f' && header[5] == 't' && header[6] == 'y' && header[7] == 'p'));
        }

        public static List<EpubLocalByteContentFileRef> GetImageOnlyPages(IReadOnlyList<EpubLocalByteContentFileRef> images, List<EpubLocalTextContentFileRef> readingOrder, IEnumerable<EpubLocalTextContentFileRef> styles)
        {
            var budget = MaxTotalTextBytes;

            if (images == null || images.Count == 0 || readingOrder == null || readingOrder.Count == 0)
            {
                return null;
            }

            foreach (var style in styles)
            {
                if (HasStyleEffects(ReadText(style, ref budget)))
                {
                    return null;
                }
            }

            var byPath = images.GroupBy(i => i.FilePath, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
            var pages = new List<EpubLocalByteContentFileRef>();

            foreach (var document in readingOrder)
            {
                var content = ReadText(document, ref budget);
                var folder = document.FilePath.Contains('/') ? document.FilePath[..document.FilePath.LastIndexOf('/')] : string.Empty;
                var sources = ImageSourceRegex().Matches(content)
                    .Select(m => ResolvePath(folder, Uri.UnescapeDataString(m.Groups["src"].Value.Split('#', '?')[0])))
                    .ToList();

                if (sources.Count != 1 || !byPath.TryGetValue(sources[0], out var image) || HasText(content) || HasUnknownElements(content) || ExtraContentRegex().IsMatch(content) || HasStyleEffects(content) || !IsPlainSvgWrapper(content))
                {
                    return null;
                }

                pages.Add(image);
            }

            return images.All(pages.Contains) ? pages : null;
        }

        private static bool HasUnknownElements(string content)
        {
            return ElementRegex().Matches(content).Any(m => !AllowedElements.Contains(m.Groups["name"].Value));
        }

        private static bool HasStyleEffects(string style)
        {
            var plain = CssCommentRegex().Replace(System.Net.WebUtility.HtmlDecode(style ?? string.Empty), string.Empty);

            return plain.Contains('\\') || StyleEffectRegex().IsMatch(plain);
        }

        private static bool IsPlainSvgWrapper(string content)
        {
            var wrappers = SvgRegex().Matches(content);

            if (wrappers.Count == 0)
            {
                return true;
            }

            var svg = wrappers[0];

            var image = ImageTagRegex().Match(content);
            var viewBox = GetAttribute(svg.Value, "viewBox")?.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);
            var aspect = GetAttribute(svg.Value, "preserveAspectRatio") ?? GetAttribute(image.Value, "preserveAspectRatio");

            return wrappers.Count == 1 &&
                   image.Success &&
                   viewBox is { Length: 4 } &&
                   viewBox[0] == "0" && viewBox[1] == "0" &&
                   viewBox[2] == GetAttribute(image.Value, "width") &&
                   viewBox[3] == GetAttribute(image.Value, "height") &&
                   (GetAttribute(image.Value, "x") ?? "0") == "0" &&
                   (GetAttribute(image.Value, "y") ?? "0") == "0" &&
                   aspect?.Contains("slice", StringComparison.OrdinalIgnoreCase) != true &&
                   !string.Equals(aspect, "none", StringComparison.OrdinalIgnoreCase);
        }

        private static string GetAttribute(string tag, string name)
        {
            var match = Regex.Match(tag, @"\s" + name + @"\s*=\s*[""']([^""']*)[""']", RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(RegexTimeoutMilliseconds));

            return match.Success ? match.Groups[1].Value.Trim() : null;
        }

        private static bool HasText(string content)
        {
            var body = BodyRegex().Match(content);
            var text = TagRegex().Replace(body.Success ? body.Groups["body"].Value : content, " ");

            return System.Net.WebUtility.HtmlDecode(text).Any(c => !char.IsWhiteSpace(c));
        }

        [GeneratedRegex(@"<\s*(?<name>[A-Za-z][\w:.-]*)", RegexOptions.None, RegexTimeoutMilliseconds)]
        private static partial Regex ElementRegex();

        [GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline, RegexTimeoutMilliseconds)]
        private static partial Regex CssCommentRegex();

        [GeneratedRegex(@"<svg\b[^>]*>", RegexOptions.IgnoreCase, RegexTimeoutMilliseconds)]
        private static partial Regex SvgRegex();

        [GeneratedRegex(@"<image\b[^>]*>", RegexOptions.IgnoreCase, RegexTimeoutMilliseconds)]
        private static partial Regex ImageTagRegex();

        [GeneratedRegex(@"<body\b[^>]*>(?<body>.*)</body>", RegexOptions.IgnoreCase | RegexOptions.Singleline, RegexTimeoutMilliseconds)]
        private static partial Regex BodyRegex();

        [GeneratedRegex(@"<!--.*?-->|<[^>]*>", RegexOptions.Singleline, RegexTimeoutMilliseconds)]
        private static partial Regex TagRegex();

        [GeneratedRegex(@"<(?:path|rect|circle|ellipse|line|polyline|polygon|text|use|video|audio|object|embed|canvas|iframe|math|script)\b|\s(?:transform|clip-path|mask|filter|opacity)\s*=", RegexOptions.IgnoreCase, RegexTimeoutMilliseconds)]
        private static partial Regex ExtraContentRegex();

        [GeneratedRegex(@"url\s*\(|\b(?:background|background-image|border-image|list-style-image|content|transform|clip|clip-path|mask|filter|opacity|rotate|object-position|object-view-box|object-fit|overflow|overflow-x|overflow-y|mix-blend-mode)\s*:", RegexOptions.IgnoreCase, RegexTimeoutMilliseconds)]
        private static partial Regex StyleEffectRegex();
    }
}
