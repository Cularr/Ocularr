using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.TvTests.ChapterRepositoryTests
{
    [TestFixture]
    public class FindChapterFixture : DbTest<ChapterRepository, Chapter>
    {
        private Chapter _chapter1;
        private Chapter _chapter2;

        [SetUp]
        public void Setup()
        {
            _chapter1 = Builder<Chapter>.CreateNew()
                                       .With(e => e.SeriesId = 1)
                                       .With(e => e.VolumeNumber = 1)
                                       .With(e => e.SceneVolumeNumber = 2)
                                       .With(e => e.ChapterNumber = 3)
                                       .With(e => e.AbsoluteChapterNumber = 3)
                                       .With(e => e.SceneChapterNumber = 4)
                                       .BuildNew();

            _chapter2 = Builder<Chapter>.CreateNew()
                                        .With(e => e.SeriesId = 1)
                                        .With(e => e.VolumeNumber = 1)
                                        .With(e => e.SceneVolumeNumber = 2)
                                        .With(e => e.ChapterNumber = 4)
                                        .With(e => e.SceneChapterNumber = 4)
                                        .BuildNew();

            _chapter1 = Db.Insert(_chapter1);
        }

        [Test]
        public void should_find_chapter_by_scene_numbering()
        {
            Subject.FindChaptersBySceneNumbering(_chapter1.SeriesId, _chapter1.SceneVolumeNumber.Value, _chapter1.SceneChapterNumber.Value)
                   .First()
                   .Id
                   .Should()
                   .Be(_chapter1.Id);
        }

        [Test]
        public void should_find_chapter_by_standard_numbering()
        {
            Subject.Find(_chapter1.SeriesId, _chapter1.VolumeNumber, _chapter1.ChapterNumber)
                   .Id
                   .Should()
                   .Be(_chapter1.Id);
        }

        [Test]
        public void should_not_find_chapter_that_does_not_exist()
        {
            Subject.Find(_chapter1.SeriesId, _chapter1.VolumeNumber + 1, _chapter1.ChapterNumber)
                   .Should()
                   .BeNull();
        }

        [Test]
        public void should_find_chapter_by_absolute_numbering()
        {
            Subject.Find(_chapter1.SeriesId, _chapter1.AbsoluteChapterNumber.Value)
                .Id
                .Should()
                .Be(_chapter1.Id);
        }

        [Test]
        public void should_return_multiple_chapter_if_multiple_match_by_scene_numbering()
        {
            _chapter2 = Db.Insert(_chapter2);

            Subject.FindChaptersBySceneNumbering(_chapter1.SeriesId, _chapter1.SceneVolumeNumber.Value, _chapter1.SceneChapterNumber.Value)
                   .Should()
                   .HaveCount(2);
        }
    }
}
