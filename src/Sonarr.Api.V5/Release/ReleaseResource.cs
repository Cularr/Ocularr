using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Works;
using Sonarr.Api.V5.CustomFormats;
using Sonarr.Api.V5.Series;
using Sonarr.Http.REST;

namespace Sonarr.Api.V5.Release;

public class ReleaseResource : RestResource
{
    public ParsedWorkInfoResource? ParsedInfo { get; set; }
    public ReleaseInfoResource? Release { get; set; }
    public ReleaseDecisionResource? Decision { get; set; }
    public ReleaseHistoryResource? History { get; set; }
    public int QualityWeight { get; set; }
    public List<Language> Languages { get; set; } = [];
    public int? MappedVolumeNumber { get; set; }
    public decimal[] MappedChapterNumbers { get; set; } = [];
    public int[] MappedAbsoluteChapterNumbers { get; set; } = [];
    public int? MappedSeriesId { get; set; }
    public IEnumerable<ReleaseWorkResource> MappedWorkInfo { get; set; } = [];
    public bool WorkRequested { get; set; }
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
        var releaseInfo = model.RemoteWork.Release;
        var parsedWorkInfo = model.RemoteWork.ParsedWorkInfo;
        var remoteWork = model.RemoteWork;

        return new ReleaseResource
        {
            ParsedInfo = parsedWorkInfo.ToResource(),
            Release = releaseInfo.ToResource(),
            Decision = new ReleaseDecisionResource(model),

            Languages = remoteWork.Languages,
            MappedSeriesId = remoteWork.Series?.Id,
            MappedVolumeNumber = remoteWork.Works.FirstOrDefault()?.VolumeNumber,
            MappedChapterNumbers = remoteWork.Works.Select(v => v.Number ?? 0).ToArray(),
            MappedAbsoluteChapterNumbers = remoteWork.Works.Where(v => v.AbsoluteNumber.HasValue).Select(v => v.AbsoluteNumber!.Value).ToArray(),
            MappedWorkInfo = remoteWork.Works.Select(v => new ReleaseWorkResource(v)),
            WorkRequested = remoteWork.ChapterRequested,
            DownloadAllowed = remoteWork.DownloadAllowed,
            CustomFormatScore = remoteWork.CustomFormatScore,
            CustomFormats = remoteWork.CustomFormats?.ToResource(false),
            SceneMapping = remoteWork.SceneMapping?.ToResource(),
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

public class ReleaseWorkResource
{
    public int Id { get; set; }
    public int? VolumeNumber { get; set; }
    public decimal? ChapterNumber { get; set; }
    public int? AbsoluteChapterNumber { get; set; }
    public string? Title { get; set; }

    public ReleaseWorkResource()
    {
    }

    public ReleaseWorkResource(Work chapter)
    {
        Id = chapter.Id;
        VolumeNumber = chapter.VolumeNumber;
        ChapterNumber = chapter.Number;
        AbsoluteChapterNumber = chapter.AbsoluteNumber;
        Title = chapter.Title;
    }
}
