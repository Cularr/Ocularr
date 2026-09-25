using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Comic;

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

        [TestCase("Venture Bros.", 1, "{Series.Title}.{volume:00}", "Venture.Bros.01")]
        [TestCase("Venture Bros.", 1, "{Series Title} Volume {volume:00}", "Venture Bros. Volume 01")]
        [TestCase("Series Title?", 1, "{Series Title} Volume {volume:00}", "Series Title! Volume 01")]
        public void should_use_seriesFolderFormat_to_build_folder_name(string seriesTitle, int volumeNumber, string format, string expected)
        {
            _namingConfig.VolumeFolderFormat = format;

            var series = new Series { Title = seriesTitle };

            Subject.GetVolumeFolder(series, volumeNumber, _namingConfig).Should().Be(expected);
        }
    }
}
