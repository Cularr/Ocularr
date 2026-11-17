using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class SameChaptersSpecificationFixture : CoreTest<SameChaptersSpecification>
    {
        private List<Work> _chapters;

        [SetUp]
        public void Setup()
        {
            _chapters = Builder<Work>.CreateListOfSize(2)
                                        .All()
                                        .With(e => e.SeriesId = 1)
                                        .With(e => e.FileState = WorkFileState.Direct)
                                        .With(e => e.WorkFiles = new List<WorkFile> { new WorkFile { Id = 1, SeriesId = 1 } })
                                        .BuildList();

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetCoverage(It.IsAny<List<Work>>()))
                  .Returns<List<Work>>(works => WorkCoverage.Build(works, null, f => Mocker.Resolve<IWorkService>().GetWorksByFileId(f.Id)));
        }

        private void GivenChaptersInFile(List<Work> chapters)
        {
            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksByFileId(It.IsAny<int>()))
                  .Returns(chapters);
        }

        [Test]
        public void should_not_upgrade_when_new_release_contains_less_chapters()
        {
            GivenChaptersInFile(_chapters);

            Subject.IsSatisfiedBy(new List<Work> { _chapters.First() }).Should().BeFalse();
        }

        [Test]
        public void should_ignore_files_with_more_chapters_stored_in_other_series()
        {
            GivenChaptersInFile(_chapters);

            foreach (var chapter in _chapters)
            {
                chapter.WorkFiles.Value.Single().SeriesId = 2;
            }

            Subject.IsSatisfiedBy(new List<Work> { _chapters.First() }).Should().BeTrue();
        }

        [Test]
        public void should_upgrade_when_new_release_contains_more_chapters()
        {
            GivenChaptersInFile(new List<Work> { _chapters.First() });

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
            var chapters = Builder<Work>.CreateListOfSize(2)
                                        .BuildList();

            chapters.First().FileState = WorkFileState.Direct;
            chapters.First().WorkFiles = new List<WorkFile> { new WorkFile { Id = 1 } };
            chapters.Last().FileState = WorkFileState.Direct;
            chapters.Last().WorkFiles = new List<WorkFile> { new WorkFile { Id = 2 } };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksByFileId(1))
                  .Returns(new List<Work> { chapters.First() });

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksByFileId(2))
                  .Returns(new List<Work> { chapters.Last() });

            Subject.IsSatisfiedBy(chapters).Should().BeTrue();
        }
    }
}
