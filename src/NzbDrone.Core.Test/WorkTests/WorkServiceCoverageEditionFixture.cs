using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class WorkServiceCoverageEditionFixture : CoreTest<WorkService>
    {
        private SeriesWorks _seriesWorks;
        private Work _japanese;
        private WorkFile _englishFile;

        [SetUp]
        public void Setup()
        {
            _englishFile = new WorkFile { Id = 100, SeriesId = 1 };
            _japanese = new Work { Id = 1, SeriesId = 1, Kind = WorkKind.Volume, Number = 1, FileState = WorkFileState.Indirect, WorkFiles = new List<WorkFile>() };

            var english = new Work { Id = 2, SeriesId = 1, Kind = WorkKind.Volume, Number = 1, FileState = WorkFileState.Direct, WorkFiles = new List<WorkFile> { _englishFile } };
            var chapter1 = new Work { Id = 11, SeriesId = 1, Kind = WorkKind.Chapter, Number = 1, FileState = WorkFileState.Indirect, WorkFiles = new List<WorkFile>() };
            var chapter2 = new Work { Id = 12, SeriesId = 1, Kind = WorkKind.Chapter, Number = 2, FileState = WorkFileState.Indirect, WorkFiles = new List<WorkFile>() };

            _seriesWorks = new SeriesWorks
            {
                Works = new List<Work> { _japanese, english, chapter1, chapter2 },
                Collections = new List<WorkCollection> { new() { Id = 1, Monitored = true }, new() { Id = 2, Monitored = false } },
                Members = new List<WorkCollectionMember>
                {
                    new() { CollectionId = 1, WorkId = _japanese.Id },
                    new() { CollectionId = 2, WorkId = english.Id }
                },
                Bindings = new List<WorkBinding>
                {
                    new() { ParentWorkId = _japanese.Id, ChildWorkId = chapter1.Id },
                    new() { ParentWorkId = _japanese.Id, ChildWorkId = chapter2.Id },
                    new() { ParentWorkId = english.Id, ChildWorkId = chapter1.Id },
                    new() { ParentWorkId = english.Id, ChildWorkId = chapter2.Id }
                }
            };

            Mocker.GetMock<ISharedWorkNeighbourhood>()
                  .Setup(s => s.Load(1, It.IsAny<SeriesWorks>(), It.IsAny<IEnumerable<Work>>()))
                  .Returns(_seriesWorks);

            Mocker.GetMock<IWorkRepository>()
                  .Setup(s => s.GetByWorkFileId(_englishFile.Id))
                  .Returns(new List<Work> { english });
        }

        [Test]
        public void should_compare_release_with_unmonitored_edition_file_while_target_volume_is_empty()
        {
            var subject = new RemoteWork { Series = new Series { Id = 1 }, Works = new List<Work> { _japanese }, SharedSeriesWorks = _seriesWorks };

            Subject.GetCoverage(subject).AllFiles.Should().Equal(_englishFile);
        }

        [Test]
        public void should_not_replace_unmonitored_edition_file_on_import()
        {
            Subject.GetCoverage(new List<Work> { _japanese }).AllFiles.Should().BeEmpty();
        }
    }
}
