using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using VersOne.Epub;

namespace NzbDrone.Core.MediaFiles.MediaInfo
{
    public static partial class ComicEpubLayout
    {
        private static readonly HashSet<string> AllowedElements = new(StringComparer.OrdinalIgnoreCase)
        {
            "html", "head", "title", "meta", "link", "style", "body", "div", "span", "p", "section", "figure", "img", "svg", "image", "br"
        };

        public static List<EpubLocalByteContentFileRef> GetImagesInReadingOrder(IReadOnlyList<EpubLocalByteContentFileRef> images, List<EpubLocalTextContentFileRef> readingOrder)
        {
            if (images == null || images.Count == 0)
            {
                return [];
            }

            var byPath = images.GroupBy(i => i.FilePath, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
            var ordered = new List<EpubLocalByteContentFileRef>();

            foreach (var document in readingOrder ?? [])
            {
                var folder = document.FilePath.Contains('/') ? document.FilePath[..document.FilePath.LastIndexOf('/')] : string.Empty;

                foreach (Match match in ImageSourceRegex().Matches(document.ReadContent() ?? string.Empty))
                {
                    var source = Uri.UnescapeDataString(match.Groups["src"].Value.Split('#', '?')[0]);
                    if (byPath.TryGetValue(ResolvePath(folder, source), out var image) && !ordered.Contains(image))
                    {
                        ordered.Add(image);
                    }
                }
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

        [GeneratedRegex(@"<(?:img|image)\b[^>]*?\s(?:src|xlink:href|href)\s*=\s*[""'](?<src>[^""']+)[""']", RegexOptions.IgnoreCase)]
        private static partial Regex ImageSourceRegex();

        public static List<EpubLocalByteContentFileRef> GetImageOnlyPages(IReadOnlyList<EpubLocalByteContentFileRef> images, List<EpubLocalTextContentFileRef> readingOrder, IEnumerable<string> styles)
        {
            if (images == null || images.Count == 0 || readingOrder == null || readingOrder.Count == 0 || styles.Any(HasStyleEffects))
            {
                return null;
            }

            var byPath = images.GroupBy(i => i.FilePath, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
            var pages = new List<EpubLocalByteContentFileRef>();

            foreach (var document in readingOrder)
            {
                var content = document.ReadContent() ?? string.Empty;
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
            var match = Regex.Match(tag, @"\s" + name + @"\s*=\s*[""']([^""']*)[""']", RegexOptions.IgnoreCase);

            return match.Success ? match.Groups[1].Value.Trim() : null;
        }

        private static bool HasText(string content)
        {
            var body = BodyRegex().Match(content);
            var text = TagRegex().Replace(body.Success ? body.Groups["body"].Value : content, " ");

            return System.Net.WebUtility.HtmlDecode(text).Any(c => !char.IsWhiteSpace(c));
        }

        [GeneratedRegex(@"<\s*(?<name>[A-Za-z][\w:.-]*)")]
        private static partial Regex ElementRegex();

        [GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline)]
        private static partial Regex CssCommentRegex();

        [GeneratedRegex(@"<svg\b[^>]*>", RegexOptions.IgnoreCase)]
        private static partial Regex SvgRegex();

        [GeneratedRegex(@"<image\b[^>]*>", RegexOptions.IgnoreCase)]
        private static partial Regex ImageTagRegex();

        [GeneratedRegex(@"<body\b[^>]*>(?<body>.*)</body>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
        private static partial Regex BodyRegex();

        [GeneratedRegex(@"<!--.*?-->|<[^>]*>", RegexOptions.Singleline)]
        private static partial Regex TagRegex();

        [GeneratedRegex(@"<(?:path|rect|circle|ellipse|line|polyline|polygon|text|use|video|audio|object|embed|canvas|iframe|math|script)\b|\s(?:transform|clip-path|mask|filter|opacity)\s*=", RegexOptions.IgnoreCase)]
        private static partial Regex ExtraContentRegex();

        [GeneratedRegex(@"url\s*\(|\b(?:background|background-image|border-image|list-style-image|content|transform|clip|clip-path|mask|filter|opacity|rotate|object-position|object-view-box|object-fit|overflow|overflow-x|overflow-y|mix-blend-mode)\s*:", RegexOptions.IgnoreCase)]
        private static partial Regex StyleEffectRegex();
    }
}
