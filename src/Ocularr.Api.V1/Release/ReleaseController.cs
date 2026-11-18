using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Common.EnsureThat;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Download;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.History;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Validation;
using NzbDrone.Core.Works;
using Ocularr.Http;
using Ocularr.Http.REST;
using HttpStatusCode = System.Net.HttpStatusCode;

namespace Ocularr.Api.V1.Release;

[V1ApiController]
public class ReleaseController : RestController<ReleaseResource>
{
    private readonly IFetchAndParseRss _rssFetcherAndParser;
    private readonly ISearchForReleases _releaseSearchService;
    private readonly IMakeDownloadDecision _downloadDecisionMaker;
    private readonly IPrioritizeDownloadDecision _prioritizeDownloadDecision;
    private readonly IDownloadService _downloadService;
    private readonly ISeriesService _seriesService;
    private readonly IWorkService _workService;
    private readonly IParsingService _parsingService;
    private readonly IHistoryService _historyService;
    private readonly Logger _logger;

    private readonly QualityProfile _qualityProfile;
    private readonly ICached<RemoteWork> _remoteWorkCache;

    public ReleaseController(IFetchAndParseRss rssFetcherAndParser,
                         ISearchForReleases releaseSearchService,
                         IMakeDownloadDecision downloadDecisionMaker,
                         IPrioritizeDownloadDecision prioritizeDownloadDecision,
                         IDownloadService downloadService,
                         ISeriesService seriesService,
                         IWorkService workService,
                         IParsingService parsingService,
                         IHistoryService historyService,
                         ICacheManager cacheManager,
                         IQualityProfileService qualityProfileService,
                         Logger logger)
    {
        _rssFetcherAndParser = rssFetcherAndParser;
        _releaseSearchService = releaseSearchService;
        _downloadDecisionMaker = downloadDecisionMaker;
        _prioritizeDownloadDecision = prioritizeDownloadDecision;
        _downloadService = downloadService;
        _seriesService = seriesService;
        _workService = workService;
        _parsingService = parsingService;
        _historyService = historyService;
        _logger = logger;

        _qualityProfile = qualityProfileService.GetDefaultProfile(string.Empty);
        _remoteWorkCache = cacheManager.GetCache<RemoteWork>(GetType(), "remoteWorks");

        PostValidator.RuleFor(s => s.Release).NotNull();
        PostValidator.RuleFor(s => s.Release!.IndexerId).ValidId();
        PostValidator.RuleFor(s => s.Release!.Guid).NotEmpty();
    }

    [NonAction]
    public override Results<Ok<ReleaseResource>, NotFound> GetResourceByIdWithErrorHandler(int id)
    {
        return base.GetResourceByIdWithErrorHandler(id);
    }

    protected override ReleaseResource GetResourceById(int id)
    {
        throw new NotImplementedException();
    }

    [HttpPost]
    [Consumes("application/json")]
    public async Task<Results<Ok<ReleaseGrabResource>, NotFound>> DownloadRelease([FromBody] ReleaseGrabResource release)
    {
        var remoteWork = _remoteWorkCache.Find(GetCacheKey(release));

        if (remoteWork == null)
        {
            _logger.Debug("Couldn't find requested release in cache, cache timeout probably expired.");

            throw new NzbDroneClientException(HttpStatusCode.NotFound, "Couldn't find requested release in cache, try searching again");
        }

        try
        {
            if (release.Override != null)
            {
                var overrideInfo = release.Override;

                Ensure.That(overrideInfo.SeriesId, () => release.Override.SeriesId).IsNotNull();
                Ensure.That(overrideInfo.WorkIds, () => overrideInfo.WorkIds).IsNotNull();
                Ensure.That(overrideInfo.WorkIds, () => overrideInfo.WorkIds).HasItems();
                Ensure.That(overrideInfo.Quality, () => overrideInfo.Quality).IsNotNull();
                Ensure.That(overrideInfo.Languages, () => overrideInfo.Languages).IsNotNull();

                // Clone the remote chapter so we don't overwrite anything on the original
                remoteWork = new RemoteWork
                {
                    Release = remoteWork.Release,
                    ParsedWorkInfo = remoteWork.ParsedWorkInfo.JsonClone(),
                    ChapterRequested = remoteWork.ChapterRequested,
                    DownloadAllowed = remoteWork.DownloadAllowed,
                    SeedConfiguration = remoteWork.SeedConfiguration,
                    CustomFormats = remoteWork.CustomFormats,
                    CustomFormatScore = remoteWork.CustomFormatScore,
                    SeriesMatchType = remoteWork.SeriesMatchType,
                    ReleaseSource = remoteWork.ReleaseSource
                };

                remoteWork.Series = _seriesService.GetSeries(overrideInfo.SeriesId!.Value);
                remoteWork.Works = _workService.GetWorks(overrideInfo.SeriesId!.Value, overrideInfo.WorkIds);
                remoteWork.ParsedWorkInfo.Quality = overrideInfo.Quality;
                remoteWork.Languages = overrideInfo.Languages;
            }

            if (remoteWork.Series == null)
            {
                if (release.SearchInfo?.WorkId.HasValue == true)
                {
                    var workId = release.SearchInfo!.WorkId!.Value;
                    var chapter = release.SearchInfo.SeriesId.HasValue
                        ? _workService.GetWorksBySeries(release.SearchInfo.SeriesId.Value).SingleOrDefault(w => w.Id == workId)
                        : _workService.GetWork(workId);

                    if (chapter == null)
                    {
                        throw new NzbDroneClientException(HttpStatusCode.NotFound, "Work is not part of this series");
                    }

                    remoteWork.Series = _seriesService.GetSeries(chapter.SeriesId);
                    remoteWork.Works = new List<Work> { chapter };
                }
                else if (release.SearchInfo?.SeriesId.HasValue == true)
                {
                    var series = _seriesService.GetSeries(release.SearchInfo.SeriesId.Value);
                    var chapters = _parsingService.GetWorks(remoteWork.ParsedWorkInfo, series);

                    if (chapters.Empty())
                    {
                        throw new NzbDroneClientException(HttpStatusCode.NotFound, "Unable to parse chapters in the release, will need to be manually provided");
                    }

                    remoteWork.Series = series;
                    remoteWork.Works = chapters;
                }
                else
                {
                    throw new NzbDroneClientException(HttpStatusCode.NotFound, "Unable to find matching series and chapters, will need to be manually provided");
                }
            }
            else if (remoteWork.Works.Empty())
            {
                var chapters = _parsingService.GetWorks(remoteWork.ParsedWorkInfo, remoteWork.Series);

                if (chapters.Empty() && release.SearchInfo?.WorkId.HasValue == true)
                {
                    var workId = release.SearchInfo!.WorkId!.Value;
                    remoteWork.Series = release.SearchInfo.SeriesId.HasValue ? _seriesService.GetSeries(release.SearchInfo.SeriesId.Value) : remoteWork.Series;
                    chapters = _workService.GetWorksBySeries(remoteWork.Series.Id).Where(w => w.Id == workId).ToList();
                }

                remoteWork.Works = chapters;
            }

            if (remoteWork.Works.Empty())
            {
                throw new NzbDroneClientException(HttpStatusCode.NotFound, "Unable to parse chapters in the release, will need to be manually provided");
            }

            await _downloadService.DownloadReport(remoteWork, release.Override?.DownloadClientId);
        }
        catch (ReleaseDownloadException ex)
        {
            _logger.Error(ex, ex.Message);
            throw new NzbDroneClientException(HttpStatusCode.Conflict, $"Getting release from indexer failed: {ex.Message}");
        }

        return TypedResults.Ok(release);
    }

    [HttpGet]
    [Produces("application/json")]
    public async Task<Results<Ok<List<ReleaseResource>>, BadRequest>> GetReleases(int? seriesId, int? workId, int? volumeWorkId, int? volumeNumber = null)
    {
        if (workId.HasValue)
        {
            return TypedResults.Ok(await GetWorkReleases(seriesId, workId.Value));
        }

        if (seriesId.HasValue && volumeWorkId.HasValue)
        {
            return TypedResults.Ok(await GetVolumeReleases(seriesId.Value, volumeWorkId.Value));
        }

        if (seriesId.HasValue && volumeNumber.HasValue)
        {
            return TypedResults.Ok(await GetYearReleases(seriesId.Value, volumeNumber.Value));
        }

        if (seriesId.HasValue || volumeWorkId.HasValue || volumeNumber.HasValue)
        {
            throw new NzbDroneClientException(HttpStatusCode.BadRequest, "seriesId and volumeWorkId or volumeNumber must be provided together");
        }

        return TypedResults.Ok(await GetRss());
    }

    private async Task<List<ReleaseResource>> GetWorkReleases(int? seriesId, int workId)
    {
        var work = seriesId.HasValue ? _workService.GetWorksBySeries(seriesId.Value).SingleOrDefault(w => w.Id == workId) : null;

        if (seriesId.HasValue && work == null)
        {
            throw new NzbDroneClientException(HttpStatusCode.NotFound, "Work is not part of this series");
        }

        try
        {
            var decisions = work != null
                ? await _releaseSearchService.WorkSearch(work, true, true)
                : await _releaseSearchService.WorkSearch(workId, true, true);
            var prioritizedDecisions = _prioritizeDownloadDecision.PrioritizeDecisions(decisions);
            var history = _historyService.FindByWorkId(workId);

            return MapDecisions(prioritizedDecisions, history);
        }
        catch (SearchFailedException ex)
        {
            throw new NzbDroneClientException(HttpStatusCode.BadRequest, ex.Message);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Chapter search failed: " + ex.Message);
            throw new NzbDroneClientException(HttpStatusCode.InternalServerError, ex.Message);
        }
    }

    private async Task<List<ReleaseResource>> GetVolumeReleases(int seriesId, int volumeWorkId)
    {
        try
        {
            var volume = _workService.GetWorksBySeries(seriesId).FirstOrDefault(w => w.Kind == WorkKind.Volume && w.Id == volumeWorkId);

            if (volume == null)
            {
                return new List<ReleaseResource>();
            }

            var decisions = await _releaseSearchService.VolumeSearch(volume, false, false, true, true);
            var prioritizedDecisions = _prioritizeDownloadDecision.PrioritizeDecisions(decisions);
            var history = _historyService.GetByVolume(seriesId, volume.Id, null);

            return MapDecisions(prioritizedDecisions, history);
        }
        catch (SearchFailedException ex)
        {
            throw new NzbDroneClientException(HttpStatusCode.BadRequest, ex.Message);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Volume search failed: " + ex.Message);
            throw new NzbDroneClientException(HttpStatusCode.InternalServerError, ex.Message);
        }
    }

    private async Task<List<ReleaseResource>> GetYearReleases(int seriesId, int year)
    {
        try
        {
            var decisions = await _releaseSearchService.YearSearch(seriesId, year, false, true, true);
            var prioritizedDecisions = _prioritizeDownloadDecision.PrioritizeDecisions(decisions);
            var history = _historyService.GetByYear(seriesId, year, null);

            return MapDecisions(prioritizedDecisions, history);
        }
        catch (SearchFailedException ex)
        {
            throw new NzbDroneClientException(HttpStatusCode.BadRequest, ex.Message);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Year search failed: {0}", ex.Message);
            throw new NzbDroneClientException(HttpStatusCode.InternalServerError, ex.Message);
        }
    }

    private async Task<List<ReleaseResource>> GetRss()
    {
        var reports = await _rssFetcherAndParser.Fetch();
        var decisions = _downloadDecisionMaker.GetRssDecision(reports);
        var prioritizedDecisions = _prioritizeDownloadDecision.PrioritizeDecisions(decisions);

        return MapDecisions(prioritizedDecisions, new List<WorkHistory>());
    }

    private string GetCacheKey(ReleaseResource resource)
    {
        return string.Concat(resource.Release!.IndexerId, "_", resource.Release!.Guid);
    }

    private string GetCacheKey(ReleaseGrabResource resource)
    {
        return string.Concat(resource.IndexerId, "_", resource.Guid);
    }

    private List<ReleaseResource> MapDecisions(IEnumerable<DownloadDecision> decisions, List<WorkHistory> history)
    {
        var result = new List<ReleaseResource>();

        foreach (var downloadDecision in decisions)
        {
            var release = downloadDecision.MapDecision(result.Count, _qualityProfile);

            release.History = AddHistory(downloadDecision.RemoteWork.Release, history);
            _remoteWorkCache.Set(GetCacheKey(release), downloadDecision.RemoteWork, TimeSpan.FromMinutes(30));

            result.Add(release);
        }

        return result;
    }

    private ReleaseHistoryResource? AddHistory(ReleaseInfo release, List<WorkHistory> history)
    {
        var grabbed = history.FirstOrDefault(h => h.EventType == WorkHistoryEventType.Grabbed &&
                                                  ((h.Data.TryGetValue("guid", out var guid) && guid == release.Guid) ||
                                                   (h.Data.TryGetValue("nzbInfoUrl", out var infoUrl) && infoUrl.IsNotNullOrWhiteSpace() && infoUrl.Equals(release.InfoUrl, StringComparison.Ordinal))));

        if (grabbed == null && release.DownloadProtocol == DownloadProtocol.Torrent)
        {
            if (release is not TorrentInfo torrentInfo)
            {
                return null;
            }

            if (torrentInfo.InfoHash.IsNotNullOrWhiteSpace())
            {
                grabbed = history.FirstOrDefault(h => h.EventType == WorkHistoryEventType.Grabbed &&
                                                      ReleaseComparer.SameTorrent(new ReleaseComparerModel(h),
                                                          torrentInfo));
            }

            if (grabbed == null)
            {
                grabbed = history.FirstOrDefault(h => h.EventType == WorkHistoryEventType.Grabbed &&
                                                      h.SourceTitle == release.Title &&
                                                      DownloadProtocol.TryParse(h.Data.GetValueOrDefault("protocol"), out var protocol) &&
                                                      protocol == DownloadProtocol.Torrent &&
                                                      ReleaseComparer.SameTorrent(new ReleaseComparerModel(h),
                                                          torrentInfo));
            }
        }
        else if (grabbed == null)
        {
            grabbed = history.FirstOrDefault(h => h.EventType == WorkHistoryEventType.Grabbed &&
                                                  ReleaseComparer.SameNzb(new ReleaseComparerModel(h),
                                                      release));
        }

        if (grabbed != null)
        {
            var resource = new ReleaseHistoryResource
            {
                Grabbed = grabbed.Date,
            };

            var failedHistory = history.FirstOrDefault(h => h.EventType == WorkHistoryEventType.DownloadFailed &&
                                                            h.DownloadId == grabbed.DownloadId);

            if (failedHistory != null)
            {
                resource.Failed = failedHistory.Date;
            }

            return resource;
        }

        return null;
    }
}
