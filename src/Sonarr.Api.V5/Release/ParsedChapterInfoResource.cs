using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;

namespace Sonarr.Api.V5.Release;

public class ParsedChapterInfoResource
{
    public QualityModel? Quality { get; set; }
    public string? ReleaseGroup { get; set; }
    public string? ReleaseHash { get; set; }
    public bool FullVolume { get; set; }
    public int? VolumeNumber { get; set; }
    public string? ReleaseDate { get; set; }
    public string? SeriesTitle { get; set; }
    public int[] ChapterNumbers { get; set; } = [];
    public int[] AbsoluteChapterNumbers { get; set; } = [];
    public bool IsDaily { get; set; }
    public bool IsAbsoluteNumbering { get; set; }
    public bool IsPossibleSpecialChapter { get; set; }
    public bool Special { get; set; }
    public bool IsSplitChapter { get; set; }
    public int? SplitPart { get; set; }
    public int? SplitTotal { get; set; }
}

public static class ParsedChapterInfoResourceMapper
{
    public static ParsedChapterInfoResource ToResource(this ParsedChapterInfo parsedChapterInfo) => new ParsedChapterInfoResource
    {
        Quality = parsedChapterInfo.Quality,
        ReleaseGroup = parsedChapterInfo.ReleaseGroup,
        ReleaseHash = parsedChapterInfo.ReleaseHash,
        FullVolume = parsedChapterInfo.FullVolume,
        VolumeNumber = parsedChapterInfo.VolumeNumber,
        ReleaseDate = parsedChapterInfo.ReleaseDate,
        SeriesTitle = parsedChapterInfo.SeriesTitle,
        ChapterNumbers = parsedChapterInfo.ChapterNumbers,
        AbsoluteChapterNumbers = parsedChapterInfo.AbsoluteChapterNumbers,
        IsDaily = parsedChapterInfo.IsDaily,
        IsAbsoluteNumbering = parsedChapterInfo.IsAbsoluteNumbering,
        IsPossibleSpecialChapter = parsedChapterInfo.IsPossibleSpecialChapter,
        Special = parsedChapterInfo.Special,
        IsSplitChapter = parsedChapterInfo.IsSplitChapter,
        SplitPart = parsedChapterInfo.SplitPart,
        SplitTotal = parsedChapterInfo.SplitTotal,
    };
}
