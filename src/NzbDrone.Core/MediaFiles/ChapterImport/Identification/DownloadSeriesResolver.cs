using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.History;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Identification
{
    public interface IDownloadSeriesResolver
    {
        bool IsGrabbed(DownloadClientItem downloadClientItem);
        DownloadSeriesResolution Resolve(List<string> files, params string[] names);
    }

    public class DownloadSeriesResolver : IDownloadSeriesResolver
    {
        private readonly ISeriesIdentificationService _seriesIdentificationService;
        private readonly ISeriesExternalLinkService _seriesExternalLinkService;
        private readonly IParsingService _parsingService;
        private readonly IHistoryService _historyService;

        public DownloadSeriesResolver(ISeriesIdentificationService seriesIdentificationService,
                                      ISeriesExternalLinkService seriesExternalLinkService,
                                      IParsingService parsingService,
                                      IHistoryService historyService)
        {
            _seriesIdentificationService = seriesIdentificationService;
            _seriesExternalLinkService = seriesExternalLinkService;
            _parsingService = parsingService;
            _historyService = historyService;
        }

        public bool IsGrabbed(DownloadClientItem downloadClientItem)
        {
            return downloadClientItem != null && _historyService.Find(downloadClientItem.DownloadId, WorkHistoryEventType.Grabbed).Any();
        }

        public DownloadSeriesResolution Resolve(List<string> files, params string[] names)
        {
            var fallbacks = names.Where(n => n.IsNotNullOrWhiteSpace()).Distinct().ToList();
            var groups = files.Count == 0 ? new List<LocalSeriesGroup>() : _seriesIdentificationService.Identify(files, new IdentificationConfig { Names = fallbacks, ForImport = true, Purpose = EvidencePurpose.NewDownload });
            var group = groups.Count == 1 ? groups[0] : null;
            var evidence = groups.ToEvidence();
            var linked = group?.Files.SelectMany(f => f.Links).Select(_seriesExternalLinkService.FindSeriesByLink).FirstOrDefault(s => s != null);

            if (linked != null)
            {
                return new DownloadSeriesResolution(linked, null, new List<Series>(), evidence);
            }

            if (group?.Decision == IdentificationDecision.Automatic)
            {
                return new DownloadSeriesResolution(group.Candidate.Series, group, new List<Series>(), evidence);
            }

            var ambiguousSeries = new List<Series>();

            foreach (var name in fallbacks)
            {
                var seriesMatch = _parsingService.GetSeriesMatch(name);

                if (seriesMatch.Series != null)
                {
                    return new DownloadSeriesResolution(seriesMatch.Series, groups.Count == 0 ? null : _seriesIdentificationService.MatchNamedSeries(groups, seriesMatch.Series), new List<Series>(), evidence);
                }

                if (!ambiguousSeries.IsAmbiguous())
                {
                    ambiguousSeries = seriesMatch.AmbiguousSeries;
                }
            }

            return new DownloadSeriesResolution(null, null, ambiguousSeries, evidence);
        }
    }
}
