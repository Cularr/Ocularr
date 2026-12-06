using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.OrganizerTests
{
    [TestFixture]
    public class BuildFilePathFixture : CoreTest<FileNameBuilder>
    {
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _namingConfig = NamingConfig.Default;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksBySeries(It.IsAny<int>()))
                  .Returns(new List<Work>());
        }

        [Test]
        [TestCase("Series Title - V01C05 - The Chapter Title", 1, true, "Volume {volume:00}", @"C:\Test\Series Title\Volume 01\Series Title - V01C05 - The Chapter Title.cbz")]
        [TestCase("Series Title - V01C05 - The Chapter Title", 1, true, "Volume {volume}", @"C:\Test\Series Title\Volume 1\Series Title - V01C05 - The Chapter Title.cbz")]
        [TestCase("Series Title - V01C05 - The Chapter Title", 1, false, "Volume {volume:00}", @"C:\Test\Series Title\Series Title - V01C05 - The Chapter Title.cbz")]
        [TestCase("Series Title - V01C05 - The Chapter Title", 1, false, "Volume {volume}", @"C:\Test\Series Title\Series Title - V01C05 - The Chapter Title.cbz")]
        [TestCase("Series Title - V01C05 - The Chapter Title", 1, true, "ReallyUglyVolumeFolder {volume}", @"C:\Test\Series Title\ReallyUglyVolumeFolder 1\Series Title - V01C05 - The Chapter Title.cbz")]
        [TestCase("Other Series - V00C05 - Other Chapter Title", 0, true, "Volume {volume}", @"C:\Test\Other Series\Extras\Other Series - V00C05 - Other Chapter Title.cbz")]
        public void CalculateFilePath_VolumeFolder_SingleNumber(string filename, int volumeNumber, bool useVolumeFolder, string volumeFolderFormat, string expectedPath)
        {
            var fakeChapters = Builder<Work>.CreateListOfSize(1)
                .All()
                .With(e => e.NumberLabel = null)
                .With(s => s.Title = volumeNumber == 0 ? "Other Chapter Title" : "The Chapter Title")
                .With(s => s.VolumeNumber = volumeNumber)
                .With(s => s.Number = 5)
                .Build().ToList();
            var fakeSeries = Builder<Series>.CreateNew()
                .With(s => s.Title = volumeNumber == 0 ? "Other Series" : "Series Title")
                .With(s => s.Path = volumeNumber == 0 ? @"C:\Test\Other Series".AsOsAgnostic() : @"C:\Test\Series Title".AsOsAgnostic())
                .With(s => s.VolumeFolder = useVolumeFolder)
                .With(s => s.Ordering = Order.Hierarchical)
                .Build();
            var fakeWorkFile = Builder<WorkFile>.CreateNew()
                .With(s => s.SceneName = filename)
                .Build();

            _namingConfig.VolumeFolderFormat = volumeFolderFormat;
            _namingConfig.SpecialsFolderFormat = "Extras";

            Subject.BuildFilePath(fakeChapters, fakeSeries, fakeWorkFile, ".cbz").Should().Be(expectedPath.AsOsAgnostic());
        }

        [Test]
        public void should_clean_volume_folder_when_it_contains_illegal_characters_in_series_title()
        {
            var filename = @"V01C05 - The Series Title";
            var volumeNumber = 1;
            var expectedPath = @"C:\Test\The Series Title\The Series Title - Subtitle Volume 1\V01C05 - The Series Title.cbz";

            var fakeChapters = Builder<Work>.CreateListOfSize(1)
                .All()
                .With(e => e.NumberLabel = null)
                .With(s => s.Title = "The Series Title")
                .With(s => s.VolumeNumber = volumeNumber)
                .With(s => s.Number = 5)
                .Build().ToList();
            var fakeSeries = Builder<Series>.CreateNew()
                .With(s => s.Title = "The Series Title: Subtitle")
                .With(s => s.Path = @"C:\Test\The Series Title".AsOsAgnostic())
                .With(s => s.VolumeFolder = true)
                .With(s => s.Ordering = Order.Hierarchical)
                .Build();
            var fakeWorkFile = Builder<WorkFile>.CreateNew()
                .With(s => s.SceneName = filename)
                .Build();

            _namingConfig.VolumeFolderFormat = "{Series Title} Volume {volume:0}";

            Subject.BuildFilePath(fakeChapters, fakeSeries, fakeWorkFile, ".cbz").Should().Be(expectedPath.AsOsAgnostic());
        }
    }
}
