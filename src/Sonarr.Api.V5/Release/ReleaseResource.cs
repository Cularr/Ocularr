using NzbDrone.Core.Comic;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Profiles.Qualities;
using Sonarr.Api.V5.CustomFormats;
using Sonarr.Api.V5.Series;
using Sonarr.Http.REST;

namespace Sonarr.Api.V5.Release;

public class ReleaseResource : RestResource
{
    public ParsedChapterInfoResource? ParsedInfo { get; set; }
    public ReleaseInfoResource? Release { get; set; }
    public ReleaseDecisionResource? Decision { get; set; }
    public ReleaseHistoryResource? History { get; set; }
    public int QualityWeight { get; set; }
    public List<Language> Languages { get; set; } = [];
    public int? MappedVolumeNumber { get; set; }
    public int[] MappedChapterNumbers { get; set; } = [];
    public int[] MappedAbsoluteChapterNumbers { get; set; } = [];
    public int? MappedSeriesId { get; set; }
    public IEnumerable<ReleaseChapterResource> MappedChapterInfo { get; set; } = [];
    public bool ChapterRequested { get; set; }
    public bool DownloadAllowed { get; set; }
    public int ReleaseWeight { get; set; }
    public List<CustomFormatResource>? CustomFormats { get; set; }
    public int CustomFormatScore { get; set; }
    public AlternateTitleResource? SceneMapping { get; set; }
}

public static class ReleaseResourceMapper
{
    public static ReleaseResource ToResource(this DownloadDecision model)
    {
        var releaseInfo = model.RemoteChapter.Release;
        var parsedChapterInfo = model.RemoteChapter.ParsedChapterInfo;
        var remoteChapter = model.RemoteChapter;

        return new ReleaseResource
        {
            ParsedInfo = parsedChapterInfo.ToResource(),
            Release = releaseInfo.ToResource(),
            Decision = new ReleaseDecisionResource(model),

            Languages = remoteChapter.Languages,
            MappedSeriesId = remoteChapter.Series?.Id,
            MappedVolumeNumber = remoteChapter.Chapters.FirstOrDefault()?.VolumeNumber,
            MappedChapterNumbers = remoteChapter.Chapters.Select(v => v.ChapterNumber).ToArray(),
            MappedAbsoluteChapterNumbers = remoteChapter.Chapters.Where(v => v.AbsoluteChapterNumber.HasValue).Select(v => v.AbsoluteChapterNumber!.Value).ToArray(),
            MappedChapterInfo = remoteChapter.Chapters.Select(v => new ReleaseChapterResource(v)),
            ChapterRequested = remoteChapter.ChapterRequested,
            DownloadAllowed = remoteChapter.DownloadAllowed,
            CustomFormatScore = remoteChapter.CustomFormatScore,
            CustomFormats = remoteChapter.CustomFormats?.ToResource(false),
            SceneMapping = remoteChapter.SceneMapping?.ToResource(),
        };
    }

    public static ReleaseResource MapDecision(this DownloadDecision decision, int initialWeight, QualityProfile profile)
    {
        var release = decision.ToResource();

        release.ReleaseWeight = initialWeight;

        if (release.ParsedInfo?.Quality == null)
        {
            release.QualityWeight = 0;
        }
        else
        {
            release.QualityWeight = profile.GetIndex(release.ParsedInfo.Quality.Quality).Index * 100;
            release.QualityWeight += release.ParsedInfo.Quality.Revision.Real * 10;
            release.QualityWeight += release.ParsedInfo.Quality.Revision.Version;
        }

        return release;
    }
}

public class ReleaseChapterResource
{
    public int Id { get; set; }
    public int VolumeNumber { get; set; }
    public int ChapterNumber { get; set; }
    public int? AbsoluteChapterNumber { get; set; }
    public string? Title { get; set; }

    public ReleaseChapterResource()
    {
    }

    public ReleaseChapterResource(Chapter chapter)
    {
        Id = chapter.Id;
        VolumeNumber = chapter.VolumeNumber;
        ChapterNumber = chapter.ChapterNumber;
        AbsoluteChapterNumber = chapter.AbsoluteChapterNumber;
        Title = chapter.Title;
    }
}
