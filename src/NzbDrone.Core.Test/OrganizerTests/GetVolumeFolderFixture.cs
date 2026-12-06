using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.OrganizerTests
{
    [TestFixture]
    public class GetVolumeFolderFixture : CoreTest<FileNameBuilder>
    {
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _namingConfig = NamingConfig.Default;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);
        }

        private Series GivenSeries(string title, int volumeNumber, string volumeTitle)
        {
            var series = new Series { Id = 1, Title = title };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksBySeries(series.Id))
                  .Returns(new List<Work>
                  {
                      new Work { Kind = WorkKind.Volume, InEdition = true, Number = volumeNumber, Title = volumeTitle }
                  });

            return series;
        }

        [TestCase("Series Title Bros.", 1, "{Series.Title}.{volume:00}", "Series.Title.Bros.01")]
        [TestCase("Series Title Bros.", 1, "{Series Title} Volume {volume:00}", "Series Title Bros. Volume 01")]
        [TestCase("Series Title?", 1, "{Series Title} Volume {volume:00}", "Series Title! Volume 01")]
        [TestCase("Series Title?", 1, "Volume {volume:00} - {Volume Title}", "Volume 01 - Part 1!")]
        [TestCase("Series Title?", 1, "Volume {volume:00} - {Volume CleanTitle}", "Volume 01 - Part 1")]
        public void should_use_seriesFolderFormat_to_build_folder_name(string seriesTitle, int volumeNumber, string format, string expected)
        {
            _namingConfig.VolumeFolderFormat = format;

            var series = GivenSeries(seriesTitle, volumeNumber, $"Part {volumeNumber}?");

            Subject.GetVolumeFolder(series, volumeNumber, _namingConfig).Should().Be(expected);
        }

        [Test]
        public void should_conditionally_add_title()
        {
            _namingConfig.VolumeFolderFormat = "Volume {volume:00}{ - VolumeTitle}";

            var series = GivenSeries("Series Title", 1, null);

            Subject.GetVolumeFolder(series, 1, _namingConfig).Should().Be("Volume 01");
        }

        [TestCase("Volume {volume:00} - {Volume Title}")]
        [TestCase("Volume {volume:00} - {Volume CleanTitle}")]
        public void should_not_throw_when_volume_has_no_title(string format)
        {
            _namingConfig.VolumeFolderFormat = format;

            var series = GivenSeries("Series Title", 1, null);

            Subject.GetVolumeFolder(series, 1, _namingConfig).Should().Be("Volume 01");
        }

        [Test]
        public void should_truncate_from_beginning()
        {
            _namingConfig.VolumeFolderFormat = "Volume {volume:00}{ - VolumeTitle:10}";

            var series = GivenSeries("Series Title", 1, "Partial Title");

            Subject.GetVolumeFolder(series, 1, _namingConfig).Should().Be("Volume 01 - Partial...");
        }

        [Test]
        public void should_truncate_from_from_end()
        {
            _namingConfig.VolumeFolderFormat = "Volume {volume:00}{ - VolumeTitle:-8}";

            var series = GivenSeries("Series Title", 1, "Partial Title");

            Subject.GetVolumeFolder(series, 1, _namingConfig).Should().Be("Volume 01 - ...Title");
        }

        [Test]
        public void should_only_use_title_of_volume_in_selected_edition()
        {
            _namingConfig.VolumeFolderFormat = "Volume {volume:00}{ - VolumeTitle}";

            var series = new Series { Id = 1, Title = "Series Title" };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksBySeries(series.Id))
                  .Returns(new List<Work>
                  {
                      new Work { Kind = WorkKind.Volume, InEdition = false, Number = 1, Title = "Omnibus" },
                      new Work { Kind = WorkKind.Volume, InEdition = true, Number = 1, Title = "Tankobon" }
                  });

            Subject.GetVolumeFolder(series, 1, _namingConfig).Should().Be("Volume 01 - Tankobon");
        }

        [Test]
        public void should_not_load_works_when_format_has_no_volume_title()
        {
            _namingConfig.VolumeFolderFormat = "Volume {volume:00}";

            var series = GivenSeries("Series Title", 1, "Part 1");

            Subject.GetVolumeFolder(series, 1, _namingConfig).Should().Be("Volume 01");

            Mocker.GetMock<IWorkService>()
                  .Verify(v => v.GetWorksBySeries(It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_load_works_once_when_format_uses_volume_title_twice()
        {
            _namingConfig.VolumeFolderFormat = "{Volume Title} - {Volume CleanTitle}";

            var series = GivenSeries("Series Title", 1, "Part 1");

            Subject.GetVolumeFolder(series, 1, _namingConfig).Should().Be("Part 1 - Part 1");

            Mocker.GetMock<IWorkService>()
                  .Verify(v => v.GetWorksBySeries(series.Id), Times.Once());
        }

        [Test]
        public void should_use_given_volume_title()
        {
            _namingConfig.VolumeFolderFormat = "Volume {volume:00} - {Volume Title}";

            Subject.GetVolumeFolder(new Series { Title = "Series Title" }, 1, "Part 1", _namingConfig).Should().Be("Volume 01 - Part 1");
        }
    }
}
