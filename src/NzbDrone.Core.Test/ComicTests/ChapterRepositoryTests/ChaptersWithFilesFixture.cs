using System.Collections.Generic;
using System.Linq;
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
    public class ChaptersWithFilesFixture : DbTest<ChapterRepository, Chapter>
    {
        private const int SERIES_ID = 1;
        private List<Chapter> _chapters;
        private List<ChapterFile> _chapterFiles;

        [SetUp]
        public void Setup()
        {
            _chapterFiles = Builder<ChapterFile>.CreateListOfSize(5)
                                                .All()
                                                .With(c => c.Quality = new QualityModel())
                                                .With(c => c.Languages = new List<Language> { Language.English })
                                                .BuildListOfNew();

            Db.InsertMany(_chapterFiles);

            _chapters = Builder<Chapter>.CreateListOfSize(10)
                                        .All()
                                        .With(e => e.ChapterFileId = 0)
                                        .With(e => e.SeriesId = SERIES_ID)
                                        .BuildListOfNew()
                                        .ToList();

            for (var i = 0; i < _chapterFiles.Count; i++)
            {
                _chapters[i].ChapterFileId = _chapterFiles[i].Id;
            }

            Db.InsertMany(_chapters);
        }

        [Test]
        public void should_only_get_files_that_have_chapter_files()
        {
            var result = Subject.ChaptersWithFiles(SERIES_ID);

            result.Should().OnlyContain(e => e.ChapterFileId > 0);
            result.Should().HaveCount(_chapterFiles.Count);
        }

        [Test]
        public void should_only_contain_chapters_for_the_given_series()
        {
            var chapterFile = Builder<ChapterFile>.CreateNew()
                                                  .With(f => f.RelativePath = "another path")
                                                  .With(c => c.Quality = new QualityModel())
                                                  .With(c => c.Languages = new List<Language> { Language.English })
                                                  .BuildNew();

            Db.Insert(chapterFile);

            var chapter = Builder<Chapter>.CreateNew()
                                          .With(e => e.SeriesId = SERIES_ID + 10)
                                          .With(e => e.ChapterFileId = chapterFile.Id)
                                          .BuildNew();

            Db.Insert(chapter);

            Subject.ChaptersWithFiles(chapter.SeriesId).Should().OnlyContain(e => e.SeriesId == chapter.SeriesId);
        }

        [Test]
        public void should_have_chapter_file_loaded()
        {
            Subject.ChaptersWithFiles(SERIES_ID).Should().OnlyContain(e => e.ChapterFile.IsLoaded);
        }
    }
}
