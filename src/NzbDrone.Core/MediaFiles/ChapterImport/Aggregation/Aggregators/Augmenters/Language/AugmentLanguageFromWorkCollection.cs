using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators.Augmenters.Language
{
    public class AugmentLanguageFromWorkCollection : IAugmentLanguage
    {
        private readonly IWorkService _workService;

        public AugmentLanguageFromWorkCollection(IWorkService workService)
        {
            _workService = workService;
        }

        public int Order => 0;
        public string Name => "WorkCollection";

        public AugmentLanguageResult AugmentLanguage(LocalWork localWork, DownloadClientItem downloadClientItem)
        {
            if (localWork.Series == null || localWork.Works == null || localWork.Works.Empty())
            {
                return null;
            }

            var seriesWorks = localWork.SeriesWorks ?? _workService.GetSeriesWorks(localWork.Series.Id);
            var selectedCollectionId = localWork.Series.SelectedCollectionId;

            var language = localWork.Works
                .SelectMany(seriesWorks.GetCollections)
                .Where(c => c.Language.IsNotNullOrWhiteSpace())
                .OrderByDescending(c => c.Id == selectedCollectionId)
                .ThenBy(c => c.Id)
                .Select(c => IsoLanguages.Find(c.Language)?.Language)
                .FirstOrDefault(l => l != null);

            return language == null ? null : new AugmentLanguageResult(new[] { language }.ToList(), Confidence.Collection);
        }
    }
}
