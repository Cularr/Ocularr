using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class SameChaptersSpecificationFixture : CoreTest<SameChaptersSpecification>
    {
        private List<Chapter> _chapters;

        [SetUp]
        public void Setup()
        {
            _chapters = Builder<Chapter>.CreateListOfSize(2)
                                        .All()
                                        .With(e => e.ChapterFileId = 1)
                                        .BuildList();
        }

        private void GivenChaptersInFile(List<Chapter> chapters)
        {
            Mocker.GetMock<IChapterService>()
                  .Setup(s => s.GetChaptersByFileId(It.IsAny<int>()))
                  .Returns(chapters);
        }

        [Test]
        public void should_not_upgrade_when_new_release_contains_less_chapters()
        {
            GivenChaptersInFile(_chapters);

            Subject.IsSatisfiedBy(new List<Chapter> { _chapters.First() }).Should().BeFalse();
        }

        [Test]
        public void should_upgrade_when_new_release_contains_more_chapters()
        {
            GivenChaptersInFile(new List<Chapter> { _chapters.First() });

            Subject.IsSatisfiedBy(_chapters).Should().BeTrue();
        }

        [Test]
        public void should_upgrade_when_new_release_contains_the_same_chapters()
        {
            GivenChaptersInFile(_chapters);

            Subject.IsSatisfiedBy(_chapters).Should().BeTrue();
        }

        [Test]
        public void should_upgrade_when_release_contains_the_same_chapters_as_multiple_files()
        {
            var chapters = Builder<Chapter>.CreateListOfSize(2)
                                           .BuildList();

            Mocker.GetMock<IChapterService>()
                  .Setup(s => s.GetChaptersByFileId(chapters.First().ChapterFileId))
                  .Returns(new List<Chapter> { chapters.First() });

            Mocker.GetMock<IChapterService>()
                  .Setup(s => s.GetChaptersByFileId(chapters.Last().ChapterFileId))
                  .Returns(new List<Chapter> { chapters.Last() });

            Subject.IsSatisfiedBy(chapters).Should().BeTrue();
        }
    }
}
