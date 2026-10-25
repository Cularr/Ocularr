using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.OrganizerTests.FileNameBuilderTests
{
    [TestFixture]
    public class TruncatedReleaseGroupFixture : CoreTest<FileNameBuilder>
    {
        private Series _series;
        private List<Work> _chapters;
        private WorkFile _workFile;
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>
                    .CreateNew()
                    .With(s => s.Title = "Series Title")
                    .Build();

            _namingConfig = NamingConfig.Default;
            _namingConfig.MultiChapterStyle = 0;
            _namingConfig.RenameChapters = true;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);

            _chapters = new List<Work>
                        {
                            Builder<Work>.CreateNew()
                                            .With(e => e.NumberLabel = null)
                                            .With(e => e.Title = "Chapter Title 1")
                                            .With(e => e.VolumeNumber = 1)
                                            .With(e => e.Number = 1)
                                            .Build()
                        };

            _workFile = new WorkFile { Quality = new QualityModel(Quality.ScanMQ), ReleaseGroup = "OcularrTest" };

            Mocker.GetMock<IQualityDefinitionService>()
                .Setup(v => v.Get(Moq.It.IsAny<Quality>()))
                .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));

            Mocker.GetMock<ICustomFormatService>()
                  .Setup(v => v.All())
                  .Returns(new List<CustomFormat>());
        }

        private void GivenProper()
        {
            _workFile.Quality.Revision.Version = 2;
        }

        [Test]
        public void should_truncate_from_beginning()
        {
            _series.Title = "The Fantastic Life of Mr. Sisko";

            _workFile.Quality.Quality = Quality.HybridHQ;
            _workFile.ReleaseGroup = "IWishIWasALittleBitTallerIWishIWasABallerIWishIHadAGirlWhoLookedGoodIWouldCallHerIWishIHadARabbitInAHatWithABatAndASixFourImpala";
            _chapters = _chapters.Take(1).ToList();
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - {Chapter Title} {Quality Full}-{ReleaseGroup:12}";

            var result = Subject.BuildFileName(_chapters, _series, _workFile, ".cbz");
            result.Length.Should().BeLessOrEqualTo(255);
            result.Should().Be("The Fantastic Life of Mr. Sisko - V01C01 - Chapter Title 1 Hybrid HQ-IWishIWas....cbz");
        }

        [Test]
        public void should_truncate_from_from_end()
        {
            _series.Title = "The Fantastic Life of Mr. Sisko";

            _workFile.Quality.Quality = Quality.HybridHQ;
            _workFile.ReleaseGroup = "IWishIWasALittleBitTallerIWishIWasABallerIWishIHadAGirlWhoLookedGoodIWouldCallHerIWishIHadARabbitInAHatWithABatAndASixFourImpala";
            _chapters = _chapters.Take(1).ToList();
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - {Chapter Title} {Quality Full}-{ReleaseGroup:-17}";

            var result = Subject.BuildFileName(_chapters, _series, _workFile, ".cbz");
            result.Length.Should().BeLessOrEqualTo(255);
            result.Should().Be("The Fantastic Life of Mr. Sisko - V01C01 - Chapter Title 1 Hybrid HQ-...ASixFourImpala.cbz");
        }
    }
}
