using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.OrganizerTests
{
    [TestFixture]

    public class GetSeriesFolderFixture : CoreTest<FileNameBuilder>
    {
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _namingConfig = NamingConfig.Default;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);
        }

        [TestCase("30 Series Title", "{Series Title}", "30 Series Title")]
        [TestCase("30 Series Title", "{Series.Title}", "30.Series.Title")]
        [TestCase("24/7 Series Title", "{Series Title}", "24+7 Series Title")]
        [TestCase("Series Title Bros.", "{Series.Title}", "Series.Title.Bros")]
        [TestCase(".series-title", "{Series.Title}", "series-title")]
        [TestCase("30 Series Title", ".{Series.Title}.", "30.Series.Title")]
        public void should_use_seriesFolderFormat_to_build_folder_name(string seriesTitle, string format, string expected)
        {
            _namingConfig.SeriesFolderFormat = format;

            var series = new Series { Title = seriesTitle };

            Subject.GetSeriesFolder(series).Should().Be(expected);
        }
    }
}
