using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles
{
    public class ComicMarkers
    {
        private static readonly Regex ReleaseGroupMarkerRegex = new(@"\[ReleaseGroup:\s*(?<group>[^\]]+?)\s*\]", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public TranslationType TranslationType { get; set; }
        public bool Upscaled { get; set; }
        public bool CoverToCover { get; set; }
        public string ReleaseGroup { get; set; }

        public static ComicMarkers ForFile(WorkFile workFile)
        {
            var names = new[] { workFile.SceneName, workFile.OriginalFilePath, workFile.RelativePath };
            var translationType = workFile.MediaInfo?.TranslationType ?? TranslationType.Unknown;

            return new ComicMarkers
            {
                TranslationType = translationType != TranslationType.Unknown
                    ? translationType
                    : names.Select(TranslationParser.ParseTranslationType).FirstOrDefault(t => t != TranslationType.Unknown),
                Upscaled = (workFile.MediaInfo?.IsUpscaled ?? false) || names.Any(UpscaleParser.IsUpscaled),
                CoverToCover = (workFile.MediaInfo?.IsCoverToCover ?? false) || names.Any(CoverToCoverParser.IsCoverToCover),
                ReleaseGroup = workFile.ReleaseGroup
            };
        }

        public static string RemoveFrom(string text)
        {
            return text.IsNullOrWhiteSpace()
                ? string.Empty
                : CoverToCoverParser.Marker.RemoveWords(WebtoonParser.Marker.RemoveWords(UpscaleParser.Marker.RemoveWords(TranslationParser.RemoveTranslationWords(ReleaseGroupMarkerRegex.Replace(text, string.Empty).Replace('_', ' '))))).Trim();
        }

        public static string ParseReleaseGroup(string text)
        {
            var match = text.IsNullOrWhiteSpace() ? null : ReleaseGroupMarkerRegex.Match(text);

            return match is { Success: true } ? match.Groups["group"].Value : null;
        }

        public string ReplaceReleaseGroup(string text)
        {
            if (text.IsNullOrWhiteSpace())
            {
                return text;
            }

            return ReleaseGroup.IsNullOrWhiteSpace()
                ? ReleaseGroupMarkerRegex.Replace(text, string.Empty).Trim()
                : ReleaseGroupMarkerRegex.Replace(text, _ => $"[ReleaseGroup: {ReleaseGroup}]");
        }

        public string AddTranslator(string translator)
        {
            return translator.IsNullOrWhiteSpace() && TranslationType == TranslationType.Fan && ReleaseGroup.IsNotNullOrWhiteSpace()
                ? ReleaseGroup
                : translator;
        }

        public string AddTo(string text)
        {
            var missing = new List<string>();

            if (TranslationType != TranslationType.Unknown && !TranslationParser.HasTranslationMarker(text, TranslationType))
            {
                missing.Add(TranslationType == TranslationType.Machine ? "(MTL)" : "(Fan TL)");
            }

            if (Upscaled && !UpscaleParser.IsUpscaled(text))
            {
                missing.Add("(Upscaled)");
            }

            if (CoverToCover && !CoverToCoverParser.IsCoverToCover(text))
            {
                missing.Add("(c2c)");
            }

            if (ReleaseGroup.IsNotNullOrWhiteSpace() && ParseReleaseGroup(text) == null)
            {
                missing.Add($"[ReleaseGroup: {ReleaseGroup}]");
            }

            if (missing.Empty())
            {
                return text;
            }

            return text.IsNullOrWhiteSpace() ? string.Join(" ", missing) : $"{text.Trim()} {string.Join(" ", missing)}";
        }
    }
}
