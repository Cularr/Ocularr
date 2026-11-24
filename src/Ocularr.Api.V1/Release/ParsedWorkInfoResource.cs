using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;

namespace Ocularr.Api.V1.Release;

public class ParsedWorkInfoResource
{
    public QualityModel? Quality { get; set; }
    public string? ReleaseGroup { get; set; }
    public string? ReleaseHash { get; set; }
    public bool FullVolume { get; set; }
    public List<int> VolumeNumbers { get; set; } = [];
    public string? ReleaseDate { get; set; }
    public string? SeriesTitle { get; set; }
    public decimal[] ChapterNumbers { get; set; } = [];
    public decimal[] AbsoluteChapterNumbers { get; set; } = [];
    public decimal[] PackChapterNumbers { get; set; } = [];
    public bool IsChronological { get; set; }
    public bool IsAbsoluteNumbering { get; set; }
    public bool IsPossibleSpecialChapter { get; set; }
    public bool Special { get; set; }
    public bool IsSplitChapter { get; set; }
    public int? SplitPart { get; set; }
    public int? SplitTotal { get; set; }
}

public static class ParsedWorkInfoResourceMapper
{
    public static ParsedWorkInfoResource ToResource(this ParsedWorkInfo parsedWorkInfo)
    {
        return new ParsedWorkInfoResource
        {
            Quality = parsedWorkInfo.Quality,
            ReleaseGroup = parsedWorkInfo.ReleaseGroup,
            ReleaseHash = parsedWorkInfo.ReleaseHash,
            FullVolume = parsedWorkInfo.FullVolume,
            VolumeNumbers = parsedWorkInfo.VolumeNumbers,
            ReleaseDate = parsedWorkInfo.ReleaseDate,
            SeriesTitle = parsedWorkInfo.SeriesTitle,
            ChapterNumbers = parsedWorkInfo.ChapterNumbers,
            AbsoluteChapterNumbers = parsedWorkInfo.AbsoluteChapterNumbers,
            PackChapterNumbers = parsedWorkInfo.PackChapterNumbers,
            IsChronological = parsedWorkInfo.IsChronological,
            IsAbsoluteNumbering = parsedWorkInfo.IsAbsoluteNumbering,
            IsPossibleSpecialChapter = parsedWorkInfo.IsPossibleSpecialChapter,
            Special = parsedWorkInfo.Special,
            IsSplitChapter = parsedWorkInfo.IsSplitChapter,
            SplitPart = parsedWorkInfo.SplitPart,
            SplitTotal = parsedWorkInfo.SplitTotal,
        };
    }
}
