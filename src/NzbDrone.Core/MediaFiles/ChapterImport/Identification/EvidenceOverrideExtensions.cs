using System.Linq;
using System.Text.RegularExpressions;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Identification
{
    public static class EvidenceOverrideExtensions
    {
        private static readonly Regex LeadingNumberRegex = new(@"^\d+", RegexOptions.Compiled);

        public static bool HasOverrides(this LocalWorkEvidence evidence)
        {
            return evidence != null && evidence.Overrides != EvidenceOverrides.None;
        }

        public static ParsedWorkInfo ApplyOverrides(this ParsedWorkInfo info, LocalWorkEvidence evidence)
        {
            if (!evidence.HasOverrides())
            {
                return info;
            }

            info ??= new ParsedWorkInfo { SeriesTitle = evidence.SeriesTitle, ChapterNumbers = [], AbsoluteChapterNumbers = [] };

            if (evidence.Overrides.HasFlag(EvidenceOverrides.Number))
            {
                ApplyNumber(info, evidence.Number);
            }

            if (evidence.Overrides.HasFlag(EvidenceOverrides.Volume))
            {
                info.VolumeNumbers = evidence.Volume.HasValue ? [evidence.Volume.Value] : [];
                info.ReleaseDate = evidence.Volume.HasValue ? null : info.ReleaseDate;
            }

            return info.UpdateFullVolume(evidence);
        }

        public static ParsedWorkInfo UpdateFullVolume(this ParsedWorkInfo info, LocalWorkEvidence evidence)
        {
            if (!evidence.HasOverrides())
            {
                return info;
            }

            var volume = info.VolumeNumbers.Any(v => v > 0) || (evidence.Overrides.HasFlag(EvidenceOverrides.Volume) && evidence.Volume.HasValue);

            info.FullVolume = volume && info.IssueLabel.IsNullOrWhiteSpace() && (info.ChapterNumbers?.Length ?? 0) + (info.AbsoluteChapterNumbers?.Length ?? 0) == 0;

            return info;
        }

        private static void ApplyNumber(ParsedWorkInfo info, string number)
        {
            info.ChapterNumbers = [];
            info.AbsoluteChapterNumbers = [];
            info.PackChapterNumbers = [];
            info.IssueLabel = null;
            info.ReleaseDate = null;
            info.IsChapterPart = false;
            info.IsDecimalChapterPart = false;
            info.ChapterPart = null;

            if (Parser.Parser.TryParseTagNumber(number, out var parsed))
            {
                info.ChapterNumbers = [Parser.Parser.GetWorkNumber(parsed, out var chapterPart)];
                info.IsChapterPart = chapterPart.HasValue;
                info.IsDecimalChapterPart = chapterPart.HasValue;
                info.ChapterPart = chapterPart;
            }
            else if (number.IsNotNullOrWhiteSpace())
            {
                info.IssueLabel = number.Trim();

                if (LeadingNumberRegex.Match(info.IssueLabel) is { Success: true } leading)
                {
                    info.ChapterNumbers = [decimal.Parse(leading.Value)];
                }
            }
        }
    }
}
