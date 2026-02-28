using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Housekeeping.Housekeepers;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Housekeeping.Housekeepers
{
    [TestFixture]
    public class CleanupOrphanedChapterFilesFixture : DbTest<CleanupOrphanedChapterFiles, ChapterFile>
    {
        [Test]
        public void should_delete_orphaned_chapter_files()
        {
            var chapterFile = Builder<ChapterFile>.CreateNew()
                .With(h => h.Languages = new List<Language> { Language.English })
                .With(h => h.Quality = new QualityModel())
                .BuildNew();

            Db.Insert(chapterFile);
            Subject.Clean();
            AllStoredModels.Should().BeEmpty();
        }

        [Test]
        public void should_not_delete_unorphaned_chapter_files()
        {
            var chapterFiles = Builder<ChapterFile>.CreateListOfSize(2)
                .All()
                .With(h => h.Languages = new List<Language> { Language.English })
                .With(h => h.Quality = new QualityModel())
                .BuildListOfNew();

            Db.InsertMany(chapterFiles);

            var chapter = Builder<Chapter>.CreateNew()
                .With(e => e.ChapterFileId = chapterFiles.First().Id)
                .BuildNew();

            Db.Insert(chapter);

            Subject.Clean();
            AllStoredModels.Should().HaveCount(1);
            Db.All<Chapter>().Should().Contain(e => e.ChapterFileId == AllStoredModels.First().Id);
        }
    }
}
