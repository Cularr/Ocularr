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
        [TestCase("One Piece - V01C05 - The First Adventure", 1, true, "Volume {volume:00}", @"C:\Test\One Piece\Volume 01\One Piece - V01C05 - The First Adventure.cbz")]
        [TestCase("One Piece - V01C05 - The First Adventure", 1, true, "Volume {volume}", @"C:\Test\One Piece\Volume 1\One Piece - V01C05 - The First Adventure.cbz")]
        [TestCase("One Piece - V01C05 - The First Adventure", 1, false, "Volume {volume:00}", @"C:\Test\One Piece\One Piece - V01C05 - The First Adventure.cbz")]
        [TestCase("One Piece - V01C05 - The First Adventure", 1, false, "Volume {volume}", @"C:\Test\One Piece\One Piece - V01C05 - The First Adventure.cbz")]
        [TestCase("One Piece - V01C05 - The First Adventure", 1, true, "ReallyUglyVolumeFolder {volume}", @"C:\Test\One Piece\ReallyUglyVolumeFolder 1\One Piece - V01C05 - The First Adventure.cbz")]
        [TestCase("Attack on Titan - V00C05 - No Regrets", 0, true, "Volume {volume}", @"C:\Test\Attack on Titan\Extras\Attack on Titan - V00C05 - No Regrets.cbz")]
        public void CalculateFilePath_VolumeFolder_SingleNumber(string filename, int volumeNumber, bool useVolumeFolder, string volumeFolderFormat, string expectedPath)
        {
            var fakeChapters = Builder<Work>.CreateListOfSize(1)
                .All()
                .With(e => e.NumberLabel = null)
                .With(s => s.Title = volumeNumber == 0 ? "No Regrets" : "The First Adventure")
                .With(s => s.VolumeNumber = volumeNumber)
                .With(s => s.Number = 5)
                .Build().ToList();
            var fakeSeries = Builder<Series>.CreateNew()
                .With(s => s.Title = volumeNumber == 0 ? "Attack on Titan" : "One Piece")
                .With(s => s.Path = volumeNumber == 0 ? @"C:\Test\Attack on Titan".AsOsAgnostic() : @"C:\Test\One Piece".AsOsAgnostic())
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
            var filename = @"V01C05 - The Rising of the Shield Hero";
            var volumeNumber = 1;
            var expectedPath = @"C:\Test\The Rising of the Shield Hero\The Rising of the Shield Hero - Fluff Volume 1\V01C05 - The Rising of the Shield Hero.cbz";

            var fakeChapters = Builder<Work>.CreateListOfSize(1)
                .All()
                .With(e => e.NumberLabel = null)
                .With(s => s.Title = "The Rising of the Shield Hero")
                .With(s => s.VolumeNumber = volumeNumber)
                .With(s => s.Number = 5)
                .Build().ToList();
            var fakeSeries = Builder<Series>.CreateNew()
                .With(s => s.Title = "The Rising of the Shield Hero: Fluff")
                .With(s => s.Path = @"C:\Test\The Rising of the Shield Hero".AsOsAgnostic())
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
