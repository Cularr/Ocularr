using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.ImportLists.Exclusions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MetadataSource
{
    public interface IRemoteSeriesCandidateService
    {
        void Identify(LocalSeriesGroup group, Language language, string folderName);
    }

    public class RemoteSeriesCandidateService : IRemoteSeriesCandidateService
    {
        private const int MaxCalls = 3;
        private const int MaxIdCalls = MaxCalls - 1;
        private const double MajorityShare = 0.6;

        private readonly ISearchForNewSeries _searchForNewSeries;
        private readonly IProvideSeriesInfo _seriesInfo;
        private readonly IExternalLinkResolver _externalLinkResolver;
        private readonly ISeriesExternalLinkService _seriesExternalLinkService;
        private readonly IWorkExternalLinkService _workExternalLinkService;
        private readonly IImportListExclusionService _importListExclusionService;
        private readonly ISeriesIdentificationService _seriesIdentificationService;
        private readonly ISeriesCandidateService _seriesCandidateService;
        private readonly IEvidenceConsumerService _evidenceConsumerService;
        private readonly IConfigService _configService;
        private readonly Logger _logger;

        public RemoteSeriesCandidateService(ISearchForNewSeries searchForNewSeries,
                                            IProvideSeriesInfo seriesInfo,
                                            IExternalLinkResolver externalLinkResolver,
                                            ISeriesExternalLinkService seriesExternalLinkService,
                                            IWorkExternalLinkService workExternalLinkService,
                                            IImportListExclusionService importListExclusionService,
                                            ISeriesIdentificationService seriesIdentificationService,
                                            ISeriesCandidateService seriesCandidateService,
                                            IEvidenceConsumerService evidenceConsumerService,
                                            IConfigService configService,
                                            Logger logger)
        {
            _searchForNewSeries = searchForNewSeries;
            _seriesInfo = seriesInfo;
            _externalLinkResolver = externalLinkResolver;
            _seriesExternalLinkService = seriesExternalLinkService;
            _workExternalLinkService = workExternalLinkService;
            _importListExclusionService = importListExclusionService;
            _seriesIdentificationService = seriesIdentificationService;
            _seriesCandidateService = seriesCandidateService;
            _evidenceConsumerService = evidenceConsumerService;
            _configService = configService;
            _logger = logger;
        }

        public void Identify(LocalSeriesGroup group, Language language, string folderName)
        {
            IdentifyOnce(group, language, folderName);

            if (_evidenceConsumerService.Recheck(group, EvidencePurpose.Browse))
            {
                group.Mixed = false;
                IdentifyOnce(group, language, folderName);
            }
        }

        private void IdentifyOnce(LocalSeriesGroup group, Language language, string folderName)
        {
            var calls = 0;
            var candidates = FindByIds(group, language, ref calls);
            var terms = group.Mixed ? null : SearchTerms(group, folderName);

            if (!group.Mixed && terms == null)
            {
                group.Mixed = true;
                candidates = new List<CandidateSeries>();
            }
            else if (!group.Mixed && candidates.Count == 0)
            {
                candidates = Search(terms, language, ref calls).Select(ToCandidate).ToList();
            }

            _seriesIdentificationService.Decide(group, candidates);

            if (group.Candidate != null && group.Candidate.MappedWorks == null && calls < MaxCalls &&
                group.Files.Any(f => f.Year > 0 || (group.Decision != IdentificationDecision.Automatic && SeriesDistanceCalculator.LocalPageCount(f) > 0)))
            {
                LoadWorks(group.Candidate, group.Files, language);
                _seriesIdentificationService.Decide(group, candidates);
            }

            if (group.Decision == IdentificationDecision.Automatic && group.Candidate?.MappedWorks == null && group.Files.Any(f => f.Year > 0))
            {
                group.Decision = IdentificationDecision.NeedsReview;
                group.Reasons.Add("works of the series could not be loaded");
            }

            if (group.Mixed)
            {
                group.Reasons.Add("folder holds several series");
            }
        }

        private List<CandidateSeries> FindByIds(LocalSeriesGroup group, Language language, ref int calls)
        {
            var links = group.Files.SelectMany(f => f.Links).ToList();
            var folderLinks = group.Files.SelectMany(f => f.FolderLinks).Concat(group.FolderLinks).ToList();
            var isbns = group.Files.SelectMany(f => f.Isbns).Distinct().ToList();

            var found = FindLocal(links);
            found.AddRange(isbns.SelectMany(_workExternalLinkService.FindSeriesByIsbn).Where(s => s.SeriesType != SeriesType.Novel).Select(s => new SeriesLink(s, null)));

            if (found.Count == 0)
            {
                found = FindLocal(folderLinks);
            }

            if (found.Count == 0)
            {
                found = FindRemote(links, folderLinks, isbns, language, ref calls);
            }

            var distinct = found.GroupBy(f => f.Series.ForeignSeriesId).ToList();

            if (distinct.Count > 1 && FilesDisagree(group.Files, found))
            {
                group.Mixed = true;
                return new List<CandidateSeries>();
            }

            return distinct.Select(d =>
            {
                var candidate = ToCandidate(d.First().Series);
                candidate.Links.AddRange(d.Select(f => f.Link).Where(l => l != null));
                candidate.IsbnMatch = d.Any(f => f.Link == null);
                return candidate;
            }).ToList();
        }

        private static bool FilesDisagree(IEnumerable<LocalWorkEvidence> files, List<SeriesLink> found)
        {
            var linked = found.Where(f => f.Link != null).ToList();
            var sets = files.Select(file => linked.Where(f => file.Links.Any(l => LinkKey(l) == LinkKey(f.Link))).Select(f => f.Series.ForeignSeriesId).ToHashSet())
                            .Where(s => s.Count > 0)
                            .ToList();

            return sets.Count > 1 && sets.Aggregate((a, b) => a.Intersect(b).ToHashSet()).Count == 0;
        }

        private static ExternalLinkKey LinkKey(ExternalLink link)
        {
            return new ExternalLinkKey(link.Name, link.ExternalId, link.Url);
        }

        private List<SeriesLink> FindLocal(IEnumerable<ExternalLink> links)
        {
            var found = new List<SeriesLink>();

            foreach (var link in links.DistinctBy(LinkKey))
            {
                var series = _seriesExternalLinkService.FindSeriesByLink(link) is { } known ? [known] : _workExternalLinkService.FindSeriesByLink(link);

                found.AddRange(series.Where(s => s.SeriesType != SeriesType.Novel).Select(s => new SeriesLink(s, link)));
            }

            return found;
        }

        private List<SeriesLink> FindRemote(List<ExternalLink> links, List<ExternalLink> folderLinks, List<string> isbns, Language language, ref int calls)
        {
            var found = Resolve(links.Where(l => !ComicMetadataLinks.IsComicVineIssue(l)), language, ref calls);

            foreach (var isbn in isbns)
            {
                if (calls >= MaxIdCalls || found.Any(f => f.Link == null))
                {
                    break;
                }

                calls++;

                var series = Call(() => _searchForNewSeries.SearchForNewSeriesByWorkId("isbn", isbn, language))?.FirstOrDefault(s => s.SeriesType != SeriesType.Novel);

                if (series != null)
                {
                    found.Add(new SeriesLink(series, null));
                }
            }

            if (found.Count == 0)
            {
                found = Resolve(folderLinks, language, ref calls);
            }

            if (found.Count == 0)
            {
                found = Resolve(links.Where(ComicMetadataLinks.IsComicVineIssue).Take(1), language, ref calls);
            }

            return found;
        }

        private List<SeriesLink> Resolve(IEnumerable<ExternalLink> links, Language language, ref int calls)
        {
            var found = new List<SeriesLink>();

            foreach (var link in links.DistinctBy(LinkKey))
            {
                if (calls >= MaxIdCalls)
                {
                    break;
                }

                calls++;

                var series = Call(() => _externalLinkResolver.Resolve(link, language));

                if (series != null && series.SeriesType != SeriesType.Novel)
                {
                    found.Add(new SeriesLink(series, link));
                }
            }

            return found;
        }

        private static List<string> SearchTerms(LocalSeriesGroup group, string folderName)
        {
            var tagged = group.Files.Where(f => f.HasTagSeries).ToList();

            if (tagged.Count > 0)
            {
                var majority = tagged.GroupBy(f => f.SeriesTitle.CleanSeriesTitle()).OrderByDescending(g => g.Count()).First().ToList();

                if (majority.Count < MajorityShare * tagged.Count)
                {
                    return null;
                }

                var title = Value(majority[0].SeriesTitle);
                var creator = MostCommon(majority.SelectMany(f => f.Creators));
                var publisher = MostCommon(majority.Select(f => f.Publisher));

                return new[]
                {
                    Term(title, creator, publisher),
                    Term(title, creator, null),
                    title
                }.Distinct().ToList();
            }

            var terms = new List<string>();
            var parsed = group.Files.Where(f => f.ParsedTitle.IsNotNullOrWhiteSpace()).GroupBy(f => f.ParsedTitle.CleanSeriesTitle()).OrderByDescending(g => g.Count()).FirstOrDefault();

            if (parsed != null && parsed.Count() >= MajorityShare * group.Files.Count)
            {
                terms.Add(Value(parsed.First().ParsedTitle));
            }

            terms.Add(Value(folderName));

            return terms.Where(t => t.IsNotNullOrWhiteSpace()).Distinct().ToList();
        }

        private List<Series> Search(List<string> terms, Language language, ref int calls)
        {
            var ratings = ContentRatingLevels.UpTo(_configService.MaxContentRating);

            foreach (var term in terms)
            {
                if (calls >= MaxCalls)
                {
                    break;
                }

                calls++;
                var results = Call(() => _searchForNewSeries.SearchForNewSeries(term, language, ratings)) ?? new List<Series>();

                if (results.Count > 0)
                {
                    return results;
                }
            }

            return new List<Series>();
        }

        private void LoadWorks(CandidateSeries candidate, List<LocalWorkEvidence> files, Language language)
        {
            var info = Call(() => _seriesInfo.GetSeriesInfo(candidate.Series.ForeignSeriesId, language));

            if (info != null)
            {
                _seriesCandidateService.MapWorks(candidate, files, info.ToTemporarySeriesWorks());
            }
        }

        private CandidateSeries ToCandidate(Series series)
        {
            return new CandidateSeries(series)
            {
                Excluded = _importListExclusionService.FindByForeignSeriesId(series.ForeignSeriesId) != null
            };
        }

        private T Call<T>(Func<T> call)
            where T : class
        {
            try
            {
                return call();
            }
            catch (Exception ex) when (ex is NzbDroneClientException or SeriesNotFoundException or HttpException or HttpRequestException or WebException)
            {
                _logger.Debug(ex, "Gutter lookup failed during identification");
                return null;
            }
        }

        private static string Term(string title, string creator, string publisher)
        {
            var term = title;

            if (creator != null)
            {
                term += $" creator:\"{creator}\"";
            }

            if (publisher != null)
            {
                term += $" publisher:\"{publisher}\"";
            }

            return term;
        }

        private static string MostCommon(IEnumerable<string> values)
        {
            return Value(values.Where(v => v.IsNotNullOrWhiteSpace()).GroupBy(v => v).OrderByDescending(g => g.Count()).FirstOrDefault()?.Key);
        }

        private static string Value(string value)
        {
            return LocalWorkEvidence.Cap(value?.Replace("\"", string.Empty));
        }

        private sealed record SeriesLink(Series Series, ExternalLink Link);

        private readonly record struct ExternalLinkKey(string Name, string ExternalId, string Url);
    }
}
