using System.Linq;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators.Augmenters.Language
{
    public class AugmentLanguageFromDownloadClientItem : IAugmentLanguage
    {
        public int Order => 3;
        public string Name => "DownloadClientItem";

        public AugmentLanguageResult AugmentLanguage(LocalChapter localChapter, DownloadClientItem downloadClientItem)
        {
            var languages = localChapter.DownloadClientChapterInfo?.Languages;

            if (languages == null)
            {
                return null;
            }

            foreach (var chapter in localChapter.Chapters)
            {
                var chapterTitleLanguage = LanguageParser.ParseLanguages(chapter.Title);

                languages = languages.Except(chapterTitleLanguage).ToList();
            }

            return new AugmentLanguageResult(languages, Confidence.DownloadClientItem);
        }
    }
}
