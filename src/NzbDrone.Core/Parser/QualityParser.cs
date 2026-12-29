using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.Parser
{
    public partial class QualityParser
    {
        private const string WebRipPattern = @"Web[\s._-]?Rips?";
        private const string HyphenatedCreditStart = @"(?<prefix>[\p{L}\d]+)-[\p{L}\d]";

        private static readonly Logger Logger = NzbDroneLogger.GetLogger(typeof(QualityParser));

        public static string ParsePublisher(string name)
        {
            foreach (Match tag in BracketTagRegex().Matches(name))
            {
                var tagMatch = PublisherRegex().Match(tag.Groups["tag"].Value);

                if (tagMatch.Success && tagMatch.Index == 0)
                {
                    return SeparatorRegex().Replace(tagMatch.Groups["publisher"].Value, " ");
                }
            }

            var prefixMatch = PublisherRegex().Match(name);

            if (prefixMatch.Success && prefixMatch.Index == 0 && name.Substring(prefixMatch.Length).TrimStart('.', '_', ' ').StartsWith('-'))
            {
                return SeparatorRegex().Replace(prefixMatch.Groups["publisher"].Value, " ");
            }

            return null;
        }

        public static QualityModel ParseQuality(string name)
        {
            Logger.Debug("Trying to parse quality for '{0}'", name);

            if (name.IsNullOrWhiteSpace())
            {
                return new QualityModel { Quality = Quality.Unknown };
            }

            name = ReleaseTitleNormalizer.NormalizeDigits(name.Trim());

            var result = ParseQualityName(name);

            // Based on extension if quality is still unknown
            if (result.Quality == Quality.Unknown && !name.ContainsInvalidPathChars())
            {
                try
                {
                    result.Quality = MediaFileExtensions.GetQualityForExtension(Path.GetExtension(name));

                    if (result.Quality != Quality.Unknown)
                    {
                        result.SourceDetectionSource = QualityDetectionSource.Extension;
                    }
                }
                catch (ArgumentException)
                {
                    // Swallow exception for cases where string contains illegal
                    // path characters.
                }
            }

            return result;
        }

        public static string RemovePixelSizeTags(string name)
        {
            return PixelWidthTagRegex().Replace(PixelHeightRegex().Replace(name, string.Empty), string.Empty).Trim();
        }

        public static QualityModel ParseQualityName(string name)
        {
            var normalizedName = name.Replace('_', ' ').Trim();
            var result = ParseQualityModifiers(name, normalizedName);

            var sourceMatch = SelectSourceMatch(normalizedName, SourceRegex().Matches(normalizedName).ToList());
            var tier = ParseResolutionTier(normalizedName, out var hasPixelWidth);
            var inferScan = sourceMatch == null &&
                            (hasPixelWidth || CoverToCoverParser.IsCoverToCover(normalizedName) || Regex.IsMatch(normalizedName, @"\bno[\s._-]?ads\b", RegexOptions.IgnoreCase));
            var groupSource = GetGroupSource();

            if (tier != ResolutionTier.Unknown)
            {
                result.ResolutionDetectionSource = QualityDetectionSource.Name;
            }
            else if (groupSource != null && !IsSource("camera"))
            {
                tier = ResolutionTier.MQ;
            }

            // Source-based quality detection
            if (inferScan || sourceMatch != null || groupSource != null)
            {
                result.SourceDetectionSource = QualityDetectionSource.Name;

                // Scan source (generic scans)
                if (inferScan || IsSource("scan"))
                {
                    result.Quality = tier switch
                    {
                        ResolutionTier.ELQ => Quality.ScanELQ,
                        ResolutionTier.LQ => Quality.ScanLQ,
                        ResolutionTier.MQ => Quality.ScanMQ,
                        ResolutionTier.HQ => Quality.ScanHQ,
                        ResolutionTier.UHQ => Quality.ScanUHQ,
                        _ => Quality.ScanLQ
                    };
                    return result;
                }

                // Master source (publisher files)
                if (IsSource("master"))
                {
                    result.Quality = tier switch
                    {
                        ResolutionTier.Vector => Quality.MasterVector,
                        ResolutionTier.Unknown => Quality.Master,
                        _ => Quality.Master
                    };
                    return result;
                }

                // Digital source (official releases from publishers/platforms)
                if (IsSource("digital"))
                {
                    result.Quality = tier switch
                    {
                        ResolutionTier.Vector => Quality.DigitalVector,
                        ResolutionTier.ELQ => Quality.ScanELQ,
                        ResolutionTier.LQ => Quality.DigitalLQ,
                        ResolutionTier.MQ => Quality.DigitalMQ,
                        ResolutionTier.HQ => Quality.DigitalHQ,
                        ResolutionTier.UHQ => Quality.DigitalUHQ,
                        _ => Quality.DigitalLQ
                    };
                    return result;
                }

                if (tier == ResolutionTier.Vector)
                {
                    tier = ResolutionTier.Unknown;
                }

                // Hybrid source (mixed sources with enhancement)
                if (IsSource("hybrid"))
                {
                    result.Quality = tier switch
                    {
                        ResolutionTier.ELQ => Quality.ScanELQ,
                        ResolutionTier.LQ => Quality.HybridLQ,
                        ResolutionTier.MQ => Quality.HybridMQ,
                        ResolutionTier.HQ => Quality.HybridHQ,
                        ResolutionTier.UHQ => Quality.HybridUHQ,
                        _ => Quality.HybridLQ
                    };
                    return result;
                }

                // Retail source (high quality volume scans from trusted groups)
                if (IsSource("retail"))
                {
                    result.Quality = tier switch
                    {
                        ResolutionTier.ELQ => Quality.ScanELQ,
                        ResolutionTier.LQ => Quality.RetailLQ,
                        ResolutionTier.MQ => Quality.RetailMQ,
                        ResolutionTier.HQ => Quality.RetailHQ,
                        ResolutionTier.UHQ => Quality.RetailUHQ,
                        _ => Quality.RetailLQ
                    };
                    return result;
                }

                // WebRip source (aggregators like MangaDex)
                if (IsSource("webrip"))
                {
                    result.Quality = tier switch
                    {
                        ResolutionTier.ELQ => Quality.WebRipELQ,
                        ResolutionTier.LQ => Quality.WebRipLQ,
                        ResolutionTier.MQ => Quality.WebRipMQ,
                        ResolutionTier.HQ => Quality.WebRipHQ,
                        _ => Quality.WebRipLQ
                    };
                    return result;
                }

                // Camera source (phone captures, photos of pages)
                if (IsSource("camera"))
                {
                    result.Quality = tier switch
                    {
                        ResolutionTier.ELQ => Quality.CamELQ,
                        ResolutionTier.LQ => Quality.CamLQ,
                        ResolutionTier.MQ => Quality.CamMQ,
                        _ => Quality.CamELQ
                    };
                    return result;
                }
            }

            // Publisher name detection (indicates Digital source)
            if (PublisherRegex().IsMatch(normalizedName) || PlatformRegex().IsMatch(normalizedName))
            {
                result.SourceDetectionSource = QualityDetectionSource.Name;
                result.Quality = tier switch
                {
                    ResolutionTier.Vector => Quality.DigitalVector,
                    ResolutionTier.ELQ => Quality.ScanELQ,
                    ResolutionTier.LQ => Quality.ScanLQ,
                    ResolutionTier.MQ => Quality.DigitalMQ,
                    ResolutionTier.HQ => Quality.DigitalHQ,
                    ResolutionTier.UHQ => Quality.DigitalUHQ,
                    _ => Quality.DigitalMQ
                };
                return result;
            }

            if (tier != ResolutionTier.Unknown)
            {
                result.ResolutionDetectionSource = QualityDetectionSource.Name;
                result.Quality = tier switch
                {
                    ResolutionTier.ELQ => Quality.WebRipELQ,
                    ResolutionTier.LQ => Quality.WebRipLQ,
                    ResolutionTier.MQ => Quality.WebRipMQ,
                    ResolutionTier.HQ => Quality.WebRipHQ,
                    ResolutionTier.UHQ => Quality.ScanUHQ,
                    _ => Quality.Unknown
                };
                return result;
            }

            return result;

            bool IsSource(string source) => sourceMatch?.Groups[source].Success ?? groupSource == source;

            string GetGroupSource()
            {
                var stem = name;

                while (Path.HasExtension(stem))
                {
                    var stripped = ComicFolder.IsPage(stem) ? Path.ChangeExtension(stem, null) : FileExtensions.RemoveFileExtension(stem);

                    if (stripped == stem)
                    {
                        break;
                    }

                    stem = stripped;
                }

                if (Regex.IsMatch(stem, @"^[\p{L}\d]+(?:-[\p{L}\d]+)+$"))
                {
                    return null;
                }

                string fallback = null;
                var leadingTagEnd = name.StartsWith('[') ? name.IndexOf(']') : -1;
                var issueIndex = Regex.Match(normalizedName, @"\b(?:v|ch?)?\d+\b", RegexOptions.IgnoreCase).Index;

                foreach (Match match in GroupCreditRegex().Matches(stem.TrimEnd(' ', '.')))
                {
                    if ((match.Index > 0 && match.Index < leadingTagEnd) || RepackRegex().IsMatch(match.Groups["prefix"].Value))
                    {
                        continue;
                    }

                    var bracket = match.Groups["bracket"];
                    var credit = match.Groups["credit"].Value;

                    if (bracket.Success && match.Index < issueIndex && !(match.Index == 0 && bracket.Value == "["))
                    {
                        var offset = issueIndex - match.Groups["credit"].Index;
                        var separator = offset < credit.Length ? credit.IndexOfAny([',', '|'], offset) : -1;

                        if (separator < 0)
                        {
                            continue;
                        }

                        credit = credit[(separator + 1)..];
                    }

                    credit = credit.Trim();

                    if (bracket.Success && credit.Contains('-'))
                    {
                        credit = Regex.Replace(credit, @"\s*-\s*", "-");
                    }

                    var tokens = credit.Split([' ', '-', '_', '&', '+', ',', '|'], StringSplitOptions.RemoveEmptyEntries);

                    for (var i = 0; i < tokens.Length; i++)
                    {
                        switch (tokens[i].ToUpperInvariant())
                        {
                            case "EMPIRE" or "DCP" when sourceMatch == null && !inferScan && i > 0 &&
                                (bracket.Success ? credit.EndsWith(" " + tokens[i], StringComparison.Ordinal) : !tokens[i - 1].Any(char.IsLetter)):
                                break;
                            case "EMPIRE" or "DCP" or "1R0N" or "LUCAZ" or "RILLANT" or "DANKE" or "OAK":
                                fallback = "digital";
                                break;
                            case "MINUTEMEN" or "NOVUS" or "INTENSITY":
                                return "scan";
                            case "21A1" or "LIBRICIDE" or "TONER" or "PNLS":
                            case "PRINTER" when credit.Split('-', StringSplitOptions.TrimEntries).Contains(tokens[i]):
                                return fallback ?? "hybrid";
                            case "BITBOOK" or "SHUEISHA.HQ":
                            case "SHUEISHA" when i + 1 < tokens.Length && tokens[i + 1].Equals("HQ", StringComparison.OrdinalIgnoreCase):
                                return fallback ?? "retail";
                        }
                    }
                }

                return fallback;
            }
        }

        private static Match SelectSourceMatch(string name, List<Match> sourceMatches)
        {
            var trailingTags = TrailingTagsRegex().Match(name);

            if (sourceMatches.Count == 0 || !trailingTags.Success)
            {
                return sourceMatches.LastOrDefault();
            }

            var groupTag = trailingTags.Groups["tag"].Captures.Last();
            var candidates = sourceMatches.Where(m => !ReleaseGroupParser.IsBracketReleaseGroup(groupTag.Value) || m.Index < groupTag.Index || m.Index >= groupTag.EndIndex()).ToList();

            if (candidates.Count == 0)
            {
                return sourceMatches.Last();
            }

            var tags = BracketTagRegex().Matches(name);
            var explicitWebRip = candidates.LastOrDefault(m => ExplicitWebRipRegex().IsMatch(m.Groups["webrip"].Value) && tags.Any(t => t.Index < m.Index && m.EndIndex() < t.EndIndex()));

            if (explicitWebRip == null)
            {
                return candidates.Last();
            }

            var trailing = candidates.Where(m => m.Index > explicitWebRip.Index && m.Index >= trailingTags.Index).ToList();

            if (trailing.Count == 0)
            {
                return candidates.Last();
            }

            return trailing.LastOrDefault(m => m.Groups["scan"].Success || m.Groups["camera"].Success) ?? candidates.Last(m => m.Index <= explicitWebRip.Index || m.Index < trailingTags.Index);
        }

        private static ResolutionTier ParseResolutionTier(string name, out bool hasPixelWidth)
        {
            hasPixelWidth = false;
            var wxhMatch = WidthHeightRegex().Match(name);

            if (wxhMatch.Success)
            {
                var width = int.Parse(wxhMatch.Groups["width"].Value);
                var height = int.Parse(wxhMatch.Groups["height"].Value);

                return ComicPageLayout.GetTier(height, width, false);
            }

            var pxMatch = PixelWidthRegex().Match(name);

            if (pxMatch.Success)
            {
                var tier = Quality.GetTierFromWidth(int.Parse(pxMatch.Groups["width"].Value));
                hasPixelWidth = tier != ResolutionTier.Unknown;
                return tier;
            }

            var heightMatch = PixelHeightRegex().Match(name);

            if (heightMatch.Success)
            {
                return Quality.GetTierFromHeight(int.Parse(heightMatch.Groups["height"].Value));
            }

            var tiers = ResolutionRegex().Matches(name).Select(GetResolutionTier).ToList();

            return tiers.Count == 0 ? ResolutionTier.Unknown : tiers.Min();
        }

        private static ResolutionTier GetResolutionTier(Match match)
        {
            if (match.Groups["ELQ"].Success)
            {
                return ResolutionTier.ELQ;
            }

            if (match.Groups["LQ"].Success)
            {
                return ResolutionTier.LQ;
            }

            if (match.Groups["MQ"].Success)
            {
                return ResolutionTier.MQ;
            }

            if (match.Groups["HQ"].Success)
            {
                return ResolutionTier.HQ;
            }

            if (match.Groups["UHQ"].Success)
            {
                return ResolutionTier.UHQ;
            }

            if (match.Groups["Vector"].Success)
            {
                return ResolutionTier.Vector;
            }

            return ResolutionTier.Unknown;
        }

        private static QualityModel ParseQualityModifiers(string name, string normalizedName)
        {
            var result = new QualityModel { Quality = Quality.Unknown };

            var versionRegexResult = VersionRegex().Match(normalizedName);

            if (versionRegexResult.Success)
            {
                result.Revision.Version = Convert.ToInt32(versionRegexResult.Groups["version"].Value);
                result.RevisionDetectionSource = QualityDetectionSource.Name;
            }

            if (ProperRegex().IsMatch(normalizedName))
            {
                result.Revision.Version = versionRegexResult.Success ? Convert.ToInt32(versionRegexResult.Groups["version"].Value) + 1 : 2;
                result.RevisionDetectionSource = QualityDetectionSource.Name;
            }

            var fixedUploadRegexResult = FixedUploadRegex().Match(normalizedName);

            if (fixedUploadRegexResult.Success)
            {
                result.Revision.Version = fixedUploadRegexResult.Groups["fixnum"].Success ? Convert.ToInt32(fixedUploadRegexResult.Groups["fixnum"].Value) + 1 : 2;
                result.RevisionDetectionSource = QualityDetectionSource.Name;
            }

            if (PreReleaseRegex().IsMatch(normalizedName))
            {
                result.Revision.Version = 0;
                result.RevisionDetectionSource = QualityDetectionSource.Name;
            }

            var repackRegexResult = RepackRegex().Match(normalizedName);

            if (repackRegexResult.Success)
            {
                result.Revision.Version = repackRegexResult.Groups["repacknum"].Success
                    ? Convert.ToInt32(repackRegexResult.Groups["repacknum"].Value) + 1
                    : versionRegexResult.Success ? Convert.ToInt32(versionRegexResult.Groups["version"].Value) + 1 : 2;
                result.Revision.IsRepack = true;
                result.RevisionDetectionSource = QualityDetectionSource.Name;
            }

            var realRegexResult = RealRegex().Matches(name);

            if (realRegexResult.Count > 0)
            {
                result.Revision.Real = realRegexResult.Count;
                result.RevisionDetectionSource = QualityDetectionSource.Name;
            }

            return result;
        }

        // Comic source patterns, detecting where the release came from
        // Matches: "HYBRID COMIC eBook-21A1", "Retail Comic eBook-BitBook", etc.
        [GeneratedRegex(@"(?:
                                                                \b(?<camera>CAM[\s._-]?Scan|Camera[\s._-]?Scan|CAM|Camera|Phone[\s._-]?(?:Scan|Photo))|
                                                                \b(?<hybrid>HYBRID|ハイブリッド|混合版|하이브리드|ไฮบริด)[\s._-]*(?:COMIC|COMiC|Comic)?|
                                                                \b(?<retail>Retail|Einzelhandel|公式版|리테일|正版|ขายปลีก)[\s._-]*(?:COMiC|Comic)?|
                                                                \b(?<scan>SCAN(?:lation)?|スキャン|扫描|掃描|스캔|สแกน|Numérisation)[\s._-]*(?:COMIC)?|
                                                                \b(?<digital>Digital(?:[\s._-](?:MQ|HQ|UHQ|HD|FHD|UHD))?|\(Digital(?:[\s._-](?:MQ|HQ|UHQ|HD|FHD|UHD))?\)|DL版|[電电]子版|デジタル|数字版|數位版|디지털|ดิจิทัล|Numérique|Digitale)|
                                                                \b(?<webrip>" + WebRipPattern + @"|WEBMux|MangaDex|MD|MangaStream|ウェブリップ|网络版|웹립|เว็บริป)|
                                                                \b(?<master>Master|Publisher[\s._-]Source|RAW[\s._-]Source|マスター|原版|마스터|มาสเตอร์)
                                                                )(?:\b|$|[\s._-]|(?=(?:FHD|HD|SD|UHD|HQ|MQ|LQ|UHQ|ELQ|Vector|SVG)))", RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace)]
        private static partial Regex SourceRegex();

        // Resolution/quality indicators for comics
        // Matches: "720p", "HD", "FHD", "UHD", "4K", "SVG", "Vector", etc.
        [GeneratedRegex(@"(?:(?<=(?:Hybrid|Scan|Digital|Retail|Master|" + WebRipPattern + @"|CAM|Camera))|\b)(?:
                                                                (?<Vector>SVG|Vector|EPS)|
                                                                (?<UHQ>UHQ|UHD|Ultra[\s._-]?HD|4K|2160p|3200p|4096p)|
                                                                (?<HQ>Novus-HD|FHD|HQ|Full[\s._-]?HD|2K|1440p|2048p|2200p)|
                                                                (?<MQ>MQ|HD|High[\s._-]?Quality|Medium[\s._-]?Quality|900p|960p|1080p|1200p|1400p)|
                                                                (?<LQ>LQ|SD|Low[\s._-]?Quality|540p|576p|600p|720p)|
                                                                (?<ELQ>ELQ|Trash|VLQ|Very[\s._-]?Low[\s._-]?Quality|360p|480p|480i)
                                                                )\b", RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace)]
        private static partial Regex ResolutionRegex();

        // Width x Height dimensions (e.g., 1280x720, 1600x2400, 2480x3508)
        [GeneratedRegex(@"(?<!\d)(?<width>\d{3,5})\s*[xX×]\s*(?<height>\d{3,5})(?!\d)", RegexOptions.IgnoreCase)]
        private static partial Regex WidthHeightRegex();

        [GeneratedRegex(@"(?<!\d|\d\s*[-–]\s*)(?<width>\d{3,4}) ?px(?:HD)?\b|" + Parser.SourceResolutionWidth)]
        private static partial Regex PixelWidthRegex();

        [GeneratedRegex(@"[\s._-]*[(\[]x(?<height>\d{3,4})[)\]]", RegexOptions.IgnoreCase)]
        private static partial Regex PixelHeightRegex();

        [GeneratedRegex(@"[\s._-]*[(\[]\d{3,4} ?px[)\]]", RegexOptions.IgnoreCase)]
        private static partial Regex PixelWidthTagRegex();

        // Publisher indicators (help identify Digital releases)
        [GeneratedRegex(@"\b(?<publisher>Viz|Kodansha|Crunchyroll|ComiXology|Kindle|BookWalker|Seven[\s._-]Seas|Yen[\s._-]Press|Square[\s._-]Enix|Dark[\s._-]Horse|Image[\s._-]Comics|Marvel|DC[\s._-]Comics|Fantagraphics|TOKYOPOP|Denpa)\b", RegexOptions.IgnoreCase)]
        private static partial Regex PublisherRegex();

        [GeneratedRegex(@"[(\[](?:" + ParserCommon.OfficialPlatforms + @")[)\]]", RegexOptions.IgnoreCase)]
        private static partial Regex PlatformRegex();

        [GeneratedRegex(@"[\s._-]+")]
        private static partial Regex SeparatorRegex();

        [GeneratedRegex(@"[(\[](?<tag>[^()\[\]]+)[)\]]")]
        private static partial Regex BracketTagRegex();

        [GeneratedRegex(@"(?:[\s.]*\[(?<tag>[^\[\]]*)\])+\s*(?:\.[a-z0-9]{2,4})?$", RegexOptions.IgnoreCase)]
        private static partial Regex TrailingTagsRegex();

        [GeneratedRegex("^" + WebRipPattern + "$", RegexOptions.IgnoreCase)]
        private static partial Regex ExplicitWebRipRegex();

        // Scene group quality indicators
        // Known groups and their typical quality levels
        [GeneratedRegex(@"(?<bracket>[(\[{])(?<credit>[^()\[\]{}#:]+)(?:[)\]}]|$)|
                          (?:
                              (?:_{2,}|_(?=" + HyphenatedCreditStart + @")|(?<=(?:\b|_)Digital[. _])(?=\w+[-_])|(?<=[)\]}\s])-|\bComic-|(?:\b|_)eBook[\s._-])
                              (?<credit>[\p{L}\d][\w &+,|'.-]*?(?:\.HQ)?)|
                              (?<=[^\w-])(?<credit>" + HyphenatedCreditStart + @"[\w&+,|'-]*(?:\.\w+)*?)
                          )
                          (?=\s+-\s+\[|(?:\s*\((?:cb[rz]|\d+|[\w.-]+\.[a-z]+)\)|\.(?:part)?\d+|(?:\.?\s+)?\.[a-z0-9]{2,4}(?:""|\s+\(-[^()]+-\))?)?$)", RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace)]
        private static partial Regex GroupCreditRegex();

        // Proper/Repack/Version detection
        [GeneratedRegex(@"\b(?<proper>proper|fix)\b", RegexOptions.IgnoreCase)]
        private static partial Regex ProperRegex();

        [GeneratedRegex(@"[(\[]f(?<fixnum>\d)?[)\]]", RegexOptions.IgnoreCase)]
        private static partial Regex FixedUploadRegex();

        [GeneratedRegex(@"[(\[]PRE2?[)\]]", RegexOptions.IgnoreCase)]
        private static partial Regex PreReleaseRegex();

        [GeneratedRegex(@"\b(?<repack>repack|rerip)(?<repacknum>\d)?\b", RegexOptions.IgnoreCase)]
        private static partial Regex RepackRegex();

        [GeneratedRegex(@"c(?:h(?:apter)?)?[\s._-]?\d+[\s._-]*v(?<version>\d{1,9})\b|(?<=(?:^|[-_. ])C(?:h(?:ap(?:ter)?)?)?\.?[ ]?\d{1,4}(?:[ ][^\s()\[\]]+)+)[ ]v(?<version>\d{1,2})(?=$|\.[a-z0-9]{3,4}$)|\d+v(?<version>\d{1,9})\b|[ ]-[ ]\d+[ ]v(?<version>\d{1,9})\b|\[v(?<version>\d{1,9})\]|(?:FHD|HD|SD|UHD|HQ|MQ|LQ|UHQ)[\s._-]+v(?<version>\d{1,9})\b|version[\s._-](?<version>\d{1,9})(?!\d)", RegexOptions.IgnoreCase)]
        private static partial Regex VersionRegex();

        [GeneratedRegex(@"\b(?<real>REAL)\b", RegexOptions.None)]
        private static partial Regex RealRegex();
    }
}
