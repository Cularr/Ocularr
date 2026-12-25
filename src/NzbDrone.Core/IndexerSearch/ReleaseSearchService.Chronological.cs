using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.IndexerSearch
{
    public partial class ReleaseSearchService
    {
        private async Task<List<DownloadDecision>> SearchChronological(Series series, SeriesWorks seriesWorks, Work chapter, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch)
        {
            var searchSpec = Get<ChronologicalChapterSearchCriteria>(series, seriesWorks, new List<Work> { chapter }, monitoredOnly, userInvokedSearch, interactiveSearch);
            searchSpec.ReleaseDate = DateTime.ParseExact(chapter.ReleaseDate, Work.RELEASE_DATE_FORMAT, CultureInfo.InvariantCulture);
            searchSpec.Year = GetSearchYear(chapter);

            var downloadDecisions = new List<DownloadDecision>();
            downloadDecisions.AddRange(await Dispatch(indexer => indexer.Fetch(searchSpec), searchSpec));
            downloadDecisions.AddRange(await SearchChapterTitles(series, seriesWorks, new List<Work> { chapter }, monitoredOnly, userInvokedSearch, interactiveSearch));

            return DeDupeDecisions(downloadDecisions);
        }

        private async Task<List<DownloadDecision>> SearchChronologicalVolume(Series series, SeriesWorks seriesWorks, List<Work> works, bool monitoredOnly, bool userInvokedSearch, bool interactiveSearch)
        {
            var downloadDecisions = new List<DownloadDecision>();

            var chaptersToSearch = works
                .Where(w => w.Kind != WorkKind.Volume)
                .Where(ep => interactiveSearch || !monitoredOnly || ep.Monitored)
                .Where(ep => ep.CoverYear.HasValue || HasSearchDate(ep))
                .ToList();

            foreach (var yearGroup in chaptersToSearch.GroupBy(GetSearchYear))
            {
                var yearChapters = yearGroup.ToList();

                if (yearChapters.Count > 1 || !HasSearchDate(yearChapters.First()))
                {
                    var searchSpec = Get<ChronologicalVolumeSearchCriteria>(series, seriesWorks, yearChapters, monitoredOnly, userInvokedSearch, interactiveSearch);
                    searchSpec.Year = yearGroup.Key;

                    downloadDecisions.AddRange(await Dispatch(indexer => indexer.Fetch(searchSpec), searchSpec));
                    downloadDecisions.AddRange(await SearchChapterTitles(series, seriesWorks, yearChapters, monitoredOnly, userInvokedSearch, interactiveSearch));
                }
                else
                {
                    downloadDecisions.AddRange(await SearchChronological(series, seriesWorks, yearChapters.First(), monitoredOnly, userInvokedSearch, interactiveSearch));
                }
            }

            return DeDupeDecisions(downloadDecisions);
        }

        private bool HasSearchDate(Work chapter)
        {
            return chapter.ReleaseDate.IsNotNullOrWhiteSpace() && !chapter.HasPartialReleaseDate;
        }

        private int GetSearchYear(Work chapter)
        {
            return chapter.CoverYear ?? DateTime.ParseExact(chapter.ReleaseDate, Work.RELEASE_DATE_FORMAT, CultureInfo.InvariantCulture).Year;
        }
    }
}
