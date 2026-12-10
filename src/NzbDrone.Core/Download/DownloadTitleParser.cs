using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.History;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Download
{
    public interface IDownloadTitleParser
    {
        ParsedWorkInfo ParseTitle(DownloadClientItem downloadClientItem);
        Language GetGrabbedLanguage(DownloadClientItem downloadClientItem);
        HashSet<int> GetGrabbedWorkIds(DownloadClientItem downloadClientItem);
        List<Work> PreferGrabbedWorks(DownloadClientItem downloadClientItem, Series series, SeriesWorks seriesWorks, List<Work> works);
        RemoteWork PreferGrabbedWorks(DownloadClientItem downloadClientItem, RemoteWork remoteWork);
    }

    public class DownloadTitleParser : IDownloadTitleParser
    {
        private readonly IHistoryService _historyService;
        private readonly IWorkService _workService;
        private readonly ISeriesService _seriesService;

        public DownloadTitleParser(IHistoryService historyService, IWorkService workService, ISeriesService seriesService)
        {
            _historyService = historyService;
            _workService = workService;
            _seriesService = seriesService;
        }

        public ParsedWorkInfo ParseTitle(DownloadClientItem downloadClientItem)
        {
            var info = downloadClientItem == null ? null : Parser.Parser.ParseTitle(downloadClientItem.Title);

            if (info != null)
            {
                info.FallbackLanguage ??= GetGrabbedLanguage(downloadClientItem);
            }

            return info;
        }

        public Language GetGrabbedLanguage(DownloadClientItem downloadClientItem)
        {
            return GetGrabs(downloadClientItem)
                .Where(h => !IsOriginalLanguageFallback(h))
                .SelectMany(h => h.Languages ?? Enumerable.Empty<Language>())
                .FirstOrDefault(l => l != Language.Unknown);
        }

        public HashSet<int> GetGrabbedWorkIds(DownloadClientItem downloadClientItem)
        {
            return GetGrabs(downloadClientItem).Select(h => h.WorkId).ToHashSet();
        }

        public List<Work> PreferGrabbedWorks(DownloadClientItem downloadClientItem, Series series, SeriesWorks seriesWorks, List<Work> works)
        {
            var grabbed = GetGrabbedWorkIds(downloadClientItem);

            if (grabbed.Empty() || works.All(w => w.Kind != WorkKind.Volume || grabbed.Contains(w.Id)))
            {
                return works;
            }

            return (seriesWorks ?? _workService.GetSeriesWorks(series.Id)).PreferWorks(works, grabbed);
        }

        public RemoteWork PreferGrabbedWorks(DownloadClientItem downloadClientItem, RemoteWork remoteWork)
        {
            if (remoteWork?.Series != null && remoteWork.Works != null)
            {
                remoteWork.Works = PreferGrabbedWorks(downloadClientItem, remoteWork.Series, null, remoteWork.Works);
            }

            return remoteWork;
        }

        private bool IsOriginalLanguageFallback(WorkHistory grab)
        {
            var languages = grab.Languages?.Where(l => l != Language.Unknown).ToList() ?? new List<Language>();

            if (languages.Count != 1 || grab.SourceTitle.IsNullOrWhiteSpace() || LanguageParser.ParseLanguages(grab.SourceTitle).Any(l => l != Language.Unknown))
            {
                return false;
            }

            return languages[0] == _seriesService.GetSeries(new[] { grab.SeriesId }).FirstOrDefault()?.OriginalLanguage;
        }

        private List<WorkHistory> GetGrabs(DownloadClientItem downloadClientItem)
        {
            if (downloadClientItem == null || downloadClientItem.DownloadId.IsNullOrWhiteSpace())
            {
                return new List<WorkHistory>();
            }

            return _historyService.Find(downloadClientItem.DownloadId, WorkHistoryEventType.Grabbed);
        }
    }
}
