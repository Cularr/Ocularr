using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Identification
{
    [TestFixture]
    public class SeriesDistanceConsumerFixture : CoreTest
    {
        [Test]
        public void should_not_count_consumer_volume_as_disagreeing_with_file_name()
        {
            var file = new LocalWorkEvidence { Path = "/downloads/Series Title v03.cbz", FileInfo = Parser.Parser.ParsePath("/downloads/Series Title v03.cbz"), Volume = 12, Overrides = EvidenceOverrides.Volume };

            SeriesDistanceCalculator.WorkDistance(file, new List<Work>()).MaxPenalty("work_number").Should().Be(0.0);
        }

        [Test]
        public void should_count_tag_volume_disagreeing_with_file_name()
        {
            var file = new LocalWorkEvidence { Path = "/downloads/Series Title v03.cbz", FileInfo = Parser.Parser.ParsePath("/downloads/Series Title v03.cbz"), Volume = 12 };

            SeriesDistanceCalculator.WorkDistance(file, new List<Work>()).MaxPenalty("work_number").Should().Be(1.0);
        }
    }
}
