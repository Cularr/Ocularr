using System.Linq;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators.Augmenters.Language
{
    public class AugmentLanguageFromFolder : IAugmentLanguage
    {
        public int Order => 2;
        public string Name => "FolderName";

        public AugmentLanguageResult AugmentLanguage(LocalChapter localChapter, DownloadClientItem downloadClientItem)
        {
            var languages = localChapter.FolderChapterInfo?.Languages;

            if (languages == null)
            {
                return null;
            }

            foreach (var chapter in localChapter.Chapters)
            {
                var chapterTitleLanguage = LanguageParser.ParseLanguages(chapter.Title);

                languages = languages.Except(chapterTitleLanguage).ToList();
            }

            return new AugmentLanguageResult(languages, Confidence.Foldername);
        }
    }
}
