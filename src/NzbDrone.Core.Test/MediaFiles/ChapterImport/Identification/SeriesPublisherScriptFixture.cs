using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Identification
{
    [TestFixture]
    public class SeriesPublisherScriptFixture : TestBase
    {
        private Distance SeriesDistance(string publisher)
        {
            var series = new Series { Id = 1, Title = "Series Title", Publishers = new List<SeriesPublisher> { new SeriesPublisher { Name = "Seven Oasis Inc." } } };
            var file = new LocalWorkEvidence { Path = "/downloads/Series Title v01.cbz", FileInfo = Parser.Parser.ParsePath("Series Title v01.cbz"), Publisher = publisher };

            return SeriesDistanceCalculator.SeriesDistance(new[] { file }, new CandidateSeries(series));
        }

        [Test]
        public void should_not_compare_publisher_in_other_script()
        {
            SeriesDistance("七オアシス").Penalties.Should().NotContainKey("publisher");
        }
    }
}
