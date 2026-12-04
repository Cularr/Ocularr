using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.AlternativeTitles;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Identification
{
    public interface ISeriesCandidateService
    {
        List<CandidateSeries> GetLibraryCandidates(LocalSeriesGroup group, IdentificationConfig config);
        CandidateSeries GetCandidate(Series series);
        void MapWorks(CandidateSeries candidate, IEnumerable<LocalWorkEvidence> files, SeriesWorks seriesWorks = null);
    }

    public class SeriesCandidateService : ISeriesCandidateService
    {
        private readonly ISeriesService _seriesService;
        private readonly ISeriesExternalLinkService _seriesExternalLinkService;
        private readonly IWorkExternalLinkService _workExternalLinkService;
        private readonly IAlternativeTitleService _alternativeTitleService;
        private readonly ISeriesTranslationService _seriesTranslationService;
        private readonly IWorkCollectionRepository _workCollectionRepository;
        private readonly IParsingService _parsingService;
        private readonly IWorkService _workService;
        private readonly Logger _logger;

        public SeriesCandidateService(ISeriesService seriesService,
                                      ISeriesExternalLinkService seriesExternalLinkService,
                                      IWorkExternalLinkService workExternalLinkService,
                                      IAlternativeTitleService alternativeTitleService,
                                      ISeriesTranslationService seriesTranslationService,
                                      IWorkCollectionRepository workCollectionRepository,
                                      IParsingService parsingService,
                                      IWorkService workService,
                                      Logger logger)
        {
            _seriesService = seriesService;
            _seriesExternalLinkService = seriesExternalLinkService;
            _workExternalLinkService = workExternalLinkService;
            _alternativeTitleService = alternativeTitleService;
            _seriesTranslationService = seriesTranslationService;
            _workCollectionRepository = workCollectionRepository;
            _parsingService = parsingService;
            _workService = workService;
            _logger = logger;
        }

        public List<CandidateSeries> GetLibraryCandidates(LocalSeriesGroup group, IdentificationConfig config)
        {
            var workLinks = new Dictionary<int, List<ExternalLink>>();
            var series = config.OverrideSeries != null
                ? new List<Series> { config.OverrideSeries }
                : FindSeries(group, config, workLinks).Where(s => s != null).DistinctBy(s => s.Id).ToList();

            _logger.Trace("Library candidates for {0}: {1}", group, string.Join(", ", series.Select(s => s.Title)));

            return series.Select(s =>
            {
                var candidate = ToCandidate(s, group.Files);
                candidate.Links.AddRange(workLinks.GetValueOrDefault(s.Id) ?? []);

                return candidate;
            }).ToList();
        }

        public CandidateSeries GetCandidate(Series series)
        {
            return ToCandidate(series, new List<LocalWorkEvidence>());
        }

        public void MapWorks(CandidateSeries candidate, IEnumerable<LocalWorkEvidence> files, SeriesWorks seriesWorks = null)
        {
            var parsed = files.Where(f => f.FileInfo != null || f.HasOverrides() || Parser.Parser.TryParseTagNumber(f.Number, out _)).ToList();

            if (parsed.Count == 0)
            {
                candidate.MappedWorks = new Dictionary<string, List<Work>>();
                return;
            }

            seriesWorks ??= _workService.GetSeriesWorks(candidate.Series.Id);
            candidate.MappedWorks = parsed.ToDictionary(f => f.Path, f => _parsingService.GetWorks(MappingInfo(f), candidate.Series, seriesWorks) ?? new List<Work>());
        }

        private static ParsedWorkInfo MappingInfo(LocalWorkEvidence file)
        {
            var info = file.FileInfo?.JsonClone() ?? new ParsedWorkInfo { SeriesTitle = file.SeriesTitle, ChapterNumbers = [], AbsoluteChapterNumbers = [] };
            var language = file.HasTags ? IsoLanguages.Find(file.Language)?.Language : null;

            if (language != null && (info.Languages == null || info.Languages.All(l => l == Languages.Language.Unknown)))
            {
                info.Languages = new List<Languages.Language> { language };
            }

            info.ApplyOverrides(file);

            if ((info.ChapterNumbers?.Length ?? 0) + (info.AbsoluteChapterNumbers?.Length ?? 0) == 0 && !info.VolumeNumbers.Any(v => v > 0) && !(file.HasOverrides() && info.FullVolume) && Parser.Parser.TryParseTagNumber(file.Number, out var number))
            {
                info.AbsoluteChapterNumbers = [number];
            }

            return info;
        }

        private IEnumerable<Series> FindSeries(LocalSeriesGroup group, IdentificationConfig config, Dictionary<int, List<ExternalLink>> workLinks)
        {
            foreach (var link in group.Files.SelectMany(f => f.Links.Concat(f.FolderLinks)).DistinctBy(l => new { l.Name, l.ExternalId, l.Url }))
            {
                yield return _seriesExternalLinkService.FindSeriesByLink(link);

                foreach (var series in _workExternalLinkService.FindSeriesByLink(link))
                {
                    workLinks.TryAdd(series.Id, new List<ExternalLink>());
                    workLinks[series.Id].Add(link);

                    yield return series;
                }
            }

            var titles = SeriesDistanceCalculator.EvidenceTitles(group.Files);
            var year = group.Files.Select(f => f.SeriesStartYear ?? f.ParsedYear).FirstOrDefault(y => y > 0);

            foreach (var title in titles)
            {
                foreach (var series in _seriesService.FindAllByTitle(title))
                {
                    yield return series;
                }

                if (year.HasValue)
                {
                    foreach (var series in _seriesService.FindAllByTitle(title, year.Value))
                    {
                        yield return series;
                    }
                }
            }

            var alternativeIds = titles.Count == 0 ? new List<int>() : _alternativeTitleService.FindSeriesIdsByCleanTitles(titles.Select(t => t.CleanSeriesTitle()).ToList());

            foreach (var id in alternativeIds)
            {
                yield return _seriesService.GetSeries(id);
            }

            foreach (var title in titles)
            {
                foreach (var series in _seriesService.FindAllByTitleInexact(title))
                {
                    yield return series;

                    foreach (var sibling in _seriesService.FindAllByTitle(series.Title))
                    {
                        yield return sibling;
                    }
                }
            }

            foreach (var name in config.Names.Where(n => n.IsNotNullOrWhiteSpace()))
            {
                foreach (var series in Lookup(name))
                {
                    yield return series;
                }
            }
        }

        private IEnumerable<Series> Lookup(string title)
        {
            var match = _parsingService.GetSeriesMatch(title);

            if (match.Series != null)
            {
                return new[] { match.Series };
            }

            if (match.AmbiguousSeries.Any())
            {
                _logger.Debug("Multiple series found for {0}", title);
            }

            return match.AmbiguousSeries;
        }

        private CandidateSeries ToCandidate(Series series, List<LocalWorkEvidence> files)
        {
            var candidate = new CandidateSeries(series);

            candidate.Links.AddRange(_seriesExternalLinkService.GetBySeriesId(series.Id) ?? new List<ExternalLink>());
            candidate.Titles = candidate.Titles
                .Concat(_alternativeTitleService.GetAllTitlesForSeries(series.Id)?.Select(t => t.Title) ?? Enumerable.Empty<string>())
                .Concat(_seriesTranslationService.GetTranslations(series.Id)?.Select(t => t.Title) ?? Enumerable.Empty<string>())
                .Where(t => t.IsNotNullOrWhiteSpace())
                .Distinct()
                .ToList();
            candidate.Languages = candidate.Languages
                .Concat(_workCollectionRepository.GetBySeriesId(series.Id)?.Select(c => c.GetLanguage()) ?? Enumerable.Empty<Languages.Language>())
                .Distinct()
                .ToList();

            MapWorks(candidate, files);

            return candidate;
        }
    }
}
