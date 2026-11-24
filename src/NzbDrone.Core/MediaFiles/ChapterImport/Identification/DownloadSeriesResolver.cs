using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.History;
using NzbDrone.Core.Parser;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Identification
{
    public interface IDownloadSeriesResolver
    {
        bool IsGrabbed(DownloadClientItem downloadClientItem);
        (Series Series, LocalSeriesGroup Match, IReadOnlyDictionary<string, LocalWorkEvidence> Evidence) Resolve(List<string> files, params string[] names);
    }

    public class DownloadSeriesResolver : IDownloadSeriesResolver
    {
        private readonly ISeriesIdentificationService _seriesIdentificationService;
        private readonly IExternalLinkService _externalLinkService;
        private readonly IParsingService _parsingService;
        private readonly IHistoryService _historyService;

        public DownloadSeriesResolver(ISeriesIdentificationService seriesIdentificationService,
                                      IExternalLinkService externalLinkService,
                                      IParsingService parsingService,
                                      IHistoryService historyService)
        {
            _seriesIdentificationService = seriesIdentificationService;
            _externalLinkService = externalLinkService;
            _parsingService = parsingService;
            _historyService = historyService;
        }

        public bool IsGrabbed(DownloadClientItem downloadClientItem)
        {
            return downloadClientItem != null && _historyService.Find(downloadClientItem.DownloadId, WorkHistoryEventType.Grabbed).Any();
        }

        public (Series Series, LocalSeriesGroup Match, IReadOnlyDictionary<string, LocalWorkEvidence> Evidence) Resolve(List<string> files, params string[] names)
        {
            var fallbacks = names.Where(n => n.IsNotNullOrWhiteSpace()).Distinct().ToList();
            var groups = files.Count == 0 ? new List<LocalSeriesGroup>() : _seriesIdentificationService.Identify(files, new IdentificationConfig { Names = fallbacks, ForImport = true });
            var group = groups.Count == 1 ? groups[0] : null;
            var evidence = groups.ToEvidence();
            var linked = group?.Files.SelectMany(f => f.Links).Select(_externalLinkService.FindSeriesByLink).FirstOrDefault(s => s != null);

            if (linked != null)
            {
                return (linked, null, evidence);
            }

            if (group?.Decision == IdentificationDecision.Automatic)
            {
                return (group.Candidate.Series, group, evidence);
            }

            var named = fallbacks.Select(_parsingService.GetSeries).FirstOrDefault(s => s != null);

            return named == null ? (null, null, evidence) : (named, groups.Count == 0 ? null : _seriesIdentificationService.MatchNamedSeries(groups, named), evidence);
        }
    }
}
