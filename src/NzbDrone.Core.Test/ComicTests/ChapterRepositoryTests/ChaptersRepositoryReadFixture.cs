using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.TvTests.ChapterRepositoryTests
{
    [TestFixture]
    public class ChaptersRepositoryReadFixture : DbTest<ChapterRepository, Chapter>
    {
        private Series _series;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                                        .With(s => s.PagesPerChapter = 30)
                                        .BuildNew();

            Db.Insert(_series);
        }

        [Test]
        public void should_get_chapters_by_file()
        {
            var chapterFile = Builder<ChapterFile>.CreateNew()
                .With(h => h.Quality = new QualityModel())
                .With(h => h.Languages = new List<Language> { Language.English })
                .BuildNew();

            Db.Insert(chapterFile);

            var chapter = Builder<Chapter>.CreateListOfSize(2)
                                        .All()
                                        .With(e => e.SeriesId = _series.Id)
                                        .With(e => e.ChapterFileId = chapterFile.Id)
                                        .BuildListOfNew();

            Db.InsertMany(chapter);

            var chapters = Subject.GetChapterByFileId(chapterFile.Id);
            chapters.Should().HaveCount(2);
        }
    }
}
