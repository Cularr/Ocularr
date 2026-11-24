using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.RootFolders;
using Ocularr.Http;

namespace Ocularr.Api.V1.Series
{
    [V1ApiController("series/import")]
    public class SeriesImportController : Controller
    {
        private readonly IAddSeriesService _addSeriesService;
        private readonly ISeriesService _seriesService;
        private readonly IRootFolderService _rootFolderService;
        private readonly IUnsortedFolderScanner _unsortedFolderScanner;

        public SeriesImportController(IAddSeriesService addSeriesService,
                                      ISeriesService seriesService,
                                      IRootFolderService rootFolderService,
                                      IUnsortedFolderScanner unsortedFolderScanner)
        {
            _addSeriesService = addSeriesService;
            _seriesService = seriesService;
            _rootFolderService = rootFolderService;
            _unsortedFolderScanner = unsortedFolderScanner;
        }

        [HttpPost]
        [Consumes("application/json")]
        [Produces("application/json")]
        public Ok<List<SeriesResource>> Import([FromBody] List<SeriesResource> resource)
        {
            var existing = new List<NzbDrone.Core.Comic.Series>();
            var newSeries = new List<SeriesResource>();

            foreach (var item in resource)
            {
                var series = item.AddOptions?.UnsortedFiles?.Count > 0 ? _seriesService.FindByForeignSeriesId(item.ForeignSeriesId) : null;

                if (series == null)
                {
                    newSeries.Add(item);
                    continue;
                }

                _unsortedFolderScanner.ImportFiles(series, _rootFolderService.GetBestRootFolderPath(item.Path), item.AddOptions!.UnsortedFiles);
                existing.Add(series);
            }

            return TypedResults.Ok(existing.Concat(_addSeriesService.AddSeries(newSeries.ToModel())).ToList().ToResource());
        }
    }
}
