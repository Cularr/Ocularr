using System;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.TvTests.ChapterServiceTests
{
    [TestFixture]
    public class ByReleaseDateFixture : CoreTest<ChapterService>
    {
        private const int SERIES_ID = 1;
        private const string RELEASE_DATE = "2014-04-02";

        private Chapter CreateChapter(int volumeNumber, int chapterNumber)
        {
            var chapter = Builder<Chapter>.CreateNew()
                                          .With(e => e.SeriesId = 1)
                                          .With(e => e.VolumeNumber = volumeNumber)
                                          .With(e => e.ChapterNumber = chapterNumber)
                                          .With(e => e.ReleaseDate = RELEASE_DATE)
                                          .BuildNew();

            return chapter;
        }

        private void GivenChapters(params Chapter[] chapters)
        {
            Mocker.GetMock<IChapterRepository>()
                  .Setup(s => s.Find(It.IsAny<int>(), It.IsAny<string>()))
                  .Returns(chapters.ToList());
        }

        [Test]
        public void should_throw_when_multiple_regular_chapters_are_found_and_not_part_provided()
        {
            GivenChapters(CreateChapter(1, 1), CreateChapter(2, 1));

            Assert.Throws<InvalidOperationException>(() => Subject.FindChapter(SERIES_ID, RELEASE_DATE, null));
        }

        [Test]
        public void should_return_null_when_finds_no_chapter()
        {
            GivenChapters();

            Subject.FindChapter(SERIES_ID, RELEASE_DATE, null).Should().BeNull();
        }

        [Test]
        public void should_get_chapter_when_single_chapter_exists_for_release_date()
        {
            GivenChapters(CreateChapter(1, 1));

            Subject.FindChapter(SERIES_ID, RELEASE_DATE, null).Should().NotBeNull();
        }

        [Test]
        public void should_get_chapter_when_regular_chapter_and_special_share_the_same_release_date()
        {
            GivenChapters(CreateChapter(1, 1), CreateChapter(0, 1));

            Subject.FindChapter(SERIES_ID, RELEASE_DATE, null).Should().NotBeNull();
        }

        [Test]
        public void should_get_special_when_its_the_only_chapter_for_the_date_provided()
        {
            GivenChapters(CreateChapter(0, 1));

            Subject.FindChapter(SERIES_ID, RELEASE_DATE, null).Should().NotBeNull();
        }

        [Test]
        public void should_get_chapter_when_two_regular_chapters_share_the_same_release_date_and_part_is_provided()
        {
            var chapter1 = CreateChapter(1, 1);
            var chapter2 = CreateChapter(1, 2);

            GivenChapters(chapter1, chapter2);

            Subject.FindChapter(SERIES_ID, RELEASE_DATE, 1).Should().Be(chapter1);
            Subject.FindChapter(SERIES_ID, RELEASE_DATE, 2).Should().Be(chapter2);
        }
    }
}
