using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Extras.Metadata;
using NzbDrone.Core.Extras.Metadata.Consumers.ComicTags;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicTagPipelineFixture : CoreTest<ComicTagPipeline>
    {
        private Series _series;
        private WorkFile _workFile;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 1, Title = "Series Title" };
            _workFile = new WorkFile { Id = 1, SeriesId = 1 };
        }

        private Mock<IMetadata> GivenConsumer(int id, string note)
        {
            var consumer = new Mock<IMetadata>();
            consumer.SetupGet(c => c.Definition).Returns(new MetadataDefinition { Id = id, Enable = true });
            consumer.Setup(c => c.ChapterTags(_series, _workFile, It.IsAny<ComicTag>()))
                    .Returns<Series, WorkFile, ComicTag>((_, _, tag) =>
                    {
                        tag.Notes = (tag.Notes ?? string.Empty) + note;
                        return tag;
                    });

            return consumer;
        }

        [Test]
        public void should_run_consumers_in_consumer_id_order()
        {
            var second = GivenConsumer(2, "b");
            var first = GivenConsumer(1, "a");

            Mocker.GetMock<IMetadataFactory>().Setup(s => s.Enabled()).Returns(new List<IMetadata> { second.Object, first.Object });

            Subject.Apply(_series, _workFile, new ComicTag()).Notes.Should().Be("ab");
        }

        [Test]
        public void should_keep_tag_unchanged_by_default()
        {
            var comicTags = new ComicTagsMetadata { Definition = new MetadataDefinition { Id = 1, Enable = true, Settings = new ComicTagsMetadataSettings() } };
            var tag = new ComicTag { Series = "Series Title" };

            Mocker.GetMock<IMetadataFactory>().Setup(s => s.Enabled()).Returns(new List<IMetadata> { comicTags });

            Subject.Apply(_series, _workFile, tag).Should().BeSameAs(tag);
        }

        [Test]
        public void should_keep_previous_tag_when_consumer_returns_nothing()
        {
            var consumer = new Mock<IMetadata>();
            consumer.SetupGet(c => c.Definition).Returns(new MetadataDefinition { Id = 1, Enable = true });
            var tag = new ComicTag { Series = "Series Title" };

            Mocker.GetMock<IMetadataFactory>().Setup(s => s.Enabled()).Returns(new List<IMetadata> { consumer.Object, GivenConsumer(2, "b").Object });

            Subject.Apply(_series, _workFile, tag).Should().BeEquivalentTo(new ComicTag { Series = "Series Title", Notes = "b" });
        }
    }
}
