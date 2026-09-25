using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Test.Framework;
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
        }

        [Test]
        [TestCase("30 Rock - S01E05 - Chapter Title", 1, true, "Volume {volume:00}", @"C:\Test\30 Rock\Volume 01\30 Rock - S01E05 - Chapter Title.mkv")]
        [TestCase("30 Rock - S01E05 - Chapter Title", 1, true, "Volume {volume}", @"C:\Test\30 Rock\Volume 1\30 Rock - S01E05 - Chapter Title.mkv")]
        [TestCase("30 Rock - S01E05 - Chapter Title", 1, false, "Volume {volume:00}", @"C:\Test\30 Rock\30 Rock - S01E05 - Chapter Title.mkv")]
        [TestCase("30 Rock - S01E05 - Chapter Title", 1, false, "Volume {volume}", @"C:\Test\30 Rock\30 Rock - S01E05 - Chapter Title.mkv")]
        [TestCase("30 Rock - S01E05 - Chapter Title", 1, true, "ReallyUglyVolumeFolder {volume}", @"C:\Test\30 Rock\ReallyUglyVolumeFolder 1\30 Rock - S01E05 - Chapter Title.mkv")]
        [TestCase("30 Rock - S00E05 - Chapter Title", 0, true, "Volume {volume}", @"C:\Test\30 Rock\MySpecials\30 Rock - S00E05 - Chapter Title.mkv")]
        public void CalculateFilePath_VolumeFolder_SingleNumber(string filename, int volumeNumber, bool useVolumeFolder, string volumeFolderFormat, string expectedPath)
        {
            var fakeChapters = Builder<Chapter>.CreateListOfSize(1)
                .All()
                .With(s => s.Title = "Chapter Title")
                .With(s => s.VolumeNumber = volumeNumber)
                .With(s => s.ChapterNumber = 5)
                .Build().ToList();
            var fakeSeries = Builder<Series>.CreateNew()
                .With(s => s.Title = "30 Rock")
                .With(s => s.Path = @"C:\Test\30 Rock".AsOsAgnostic())
                .With(s => s.VolumeFolder = useVolumeFolder)
                .With(s => s.SeriesType = SeriesTypes.Standard)
                .Build();
            var fakeChapterFile = Builder<ChapterFile>.CreateNew()
                .With(s => s.SceneName = filename)
                .Build();

            _namingConfig.VolumeFolderFormat = volumeFolderFormat;
            _namingConfig.SpecialsFolderFormat = "MySpecials";

            Subject.BuildFilePath(fakeChapters, fakeSeries, fakeChapterFile, ".mkv").Should().Be(expectedPath.AsOsAgnostic());
        }

        [Test]
        public void should_clean_volume_folder_when_it_contains_illegal_characters_in_series_title()
        {
            var filename = @"S01E05 - Chapter Title";
            var volumeNumber = 1;
            var expectedPath = @"C:\Test\NCIS - Los Angeles\NCIS - Los Angeles Volume 1\S01E05 - Chapter Title.mkv";

            var fakeChapters = Builder<Chapter>.CreateListOfSize(1)
                .All()
                .With(s => s.Title = "Chapter Title")
                .With(s => s.VolumeNumber = volumeNumber)
                .With(s => s.ChapterNumber = 5)
                .Build().ToList();
            var fakeSeries = Builder<Series>.CreateNew()
                .With(s => s.Title = "NCIS: Los Angeles")
                .With(s => s.Path = @"C:\Test\NCIS - Los Angeles".AsOsAgnostic())
                .With(s => s.VolumeFolder = true)
                .With(s => s.SeriesType = SeriesTypes.Standard)
                .Build();
            var fakeChapterFile = Builder<ChapterFile>.CreateNew()
                .With(s => s.SceneName = filename)
                .Build();

            _namingConfig.VolumeFolderFormat = "{Series Title} Volume {volume:0}";

            Subject.BuildFilePath(fakeChapters, fakeSeries, fakeChapterFile, ".mkv").Should().Be(expectedPath.AsOsAgnostic());
        }
    }
}
