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

namespace NzbDrone.Core.Test.OrganizerTests.FileNameBuilderTests
{
    [TestFixture]

    public class ReservedDeviceNameFixture : CoreTest<FileNameBuilder>
    {
        private Series _series;
        private Chapter _chapter1;
        private ChapterFile _chapterFile;
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>
                    .CreateNew()
                    .With(s => s.Title = "South Park")
                    .Build();

            _namingConfig = NamingConfig.Default;
            _namingConfig.RenameChapters = true;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);

            _chapter1 = Builder<Chapter>.CreateNew()
                            .With(e => e.Title = "City Sushi")
                            .With(e => e.VolumeNumber = 15)
                            .With(e => e.ChapterNumber = 6)
                            .With(e => e.AbsoluteChapterNumber = 100)
                            .Build();

            _chapterFile = new ChapterFile { Quality = new QualityModel(Quality.HDTV720p), ReleaseGroup = "SonarrTest" };

            Mocker.GetMock<IQualityDefinitionService>()
                .Setup(v => v.Get(Moq.It.IsAny<Quality>()))
                .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));

            Mocker.GetMock<ICustomFormatService>()
                  .Setup(v => v.All())
                  .Returns(new List<CustomFormat>());
        }

        [TestCase("Con Game", "Con_Game")]
        [TestCase("Com1 Sat", "Com1_Sat")]
        public void should_replace_reserved_device_name_in_series_folder(string title, string expected)
        {
            _series.Title = title;
            _namingConfig.SeriesFolderFormat = "{Series.Title}";

            Subject.GetSeriesFolder(_series).Should().Be($"{expected}");
        }

        [TestCase("Con Game", "Con_Game")]
        [TestCase("Com1 Sat", "Com1_Sat")]
        public void should_replace_reserved_device_name_in_volume_folder(string title, string expected)
        {
            _series.Title = title;
            _namingConfig.VolumeFolderFormat = "{Series.Title} - Volume {Volume:00}";

            Subject.GetVolumeFolder(_series, 1).Should().Be($"{expected} - Volume 01");
        }

        [TestCase("Con Game", "Con_Game")]
        [TestCase("Com1 Sat", "Com1_Sat")]
        public void should_replace_reserved_device_name_in_file_name(string title, string expected)
        {
            _series.Title = title;
            _namingConfig.HierarchicalChapterFormat = "{Series.Title} - S{Volume:00}E{Chapter:00}";

            Subject.BuildFileName(new List<Chapter> { _chapter1 }, _series, _chapterFile).Should().Be($"{expected} - S15E06");
        }
    }
}
