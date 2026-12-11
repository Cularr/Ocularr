using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Works;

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
    public bool IsChapterPart { get; set; }
    public int? ChapterPart { get; set; }
    public int? ChapterPartTotal { get; set; }
}

public static class ParsedWorkInfoResourceMapper
{
    public static ParsedWorkInfoResource ToResource(this ParsedWorkInfo parsedWorkInfo, IReadOnlyCollection<Work>? works = null)
    {
        var taken = parsedWorkInfo.IsTakenByWork(works);

        return new ParsedWorkInfoResource
        {
            Quality = parsedWorkInfo.Quality,
            ReleaseGroup = parsedWorkInfo.ReleaseGroup,
            ReleaseHash = parsedWorkInfo.ReleaseHash,
            FullVolume = parsedWorkInfo.FullVolume,
            VolumeNumbers = parsedWorkInfo.VolumeNumbers,
            ReleaseDate = parsedWorkInfo.ReleaseDate,
            SeriesTitle = parsedWorkInfo.SeriesTitle,
            ChapterNumbers = taken ? parsedWorkInfo.GetChapterPartNumbers(parsedWorkInfo.ChapterNumbers).ToArray() : parsedWorkInfo.ChapterNumbers,
            AbsoluteChapterNumbers = taken ? parsedWorkInfo.GetChapterPartNumbers(parsedWorkInfo.AbsoluteChapterNumbers).ToArray() : parsedWorkInfo.AbsoluteChapterNumbers,
            PackChapterNumbers = parsedWorkInfo.PackChapterNumbers,
            IsChronological = parsedWorkInfo.IsChronological,
            IsAbsoluteNumbering = parsedWorkInfo.IsAbsoluteNumbering,
            IsPossibleSpecialChapter = parsedWorkInfo.IsPossibleSpecialChapter,
            Special = parsedWorkInfo.Special,
            IsChapterPart = !taken && parsedWorkInfo.IsChapterPart,
            ChapterPart = taken ? null : parsedWorkInfo.ChapterPart,
            ChapterPartTotal = taken ? null : parsedWorkInfo.ChapterPartTotal,
        };
    }
}
