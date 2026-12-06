using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport
{
    [TestFixture]
    public class LocalWorkConsumerDataFixture : CoreTest
    {
        [Test]
        public void should_hand_consumer_data_of_file_evidence_to_work_file()
        {
            var evidence = new LocalWorkEvidence { Path = "/downloads/Series Title 001.cbz" };
            evidence.ConsumerData[7] = "fingerprint";

            var localWork = new LocalWork { Path = evidence.Path, Series = new Series { Id = 1 }, Works = new List<Work> { new Work { VolumeNumber = 1 } }, Evidence = evidence };

            localWork.ToWorkFile().ConsumerData.Should().Contain(7, "fingerprint");
        }

        [Test]
        public void should_have_no_consumer_data_without_evidence()
        {
            var localWork = new LocalWork { Path = "/downloads/Series Title 001.cbz", Series = new Series { Id = 1 }, Works = new List<Work> { new Work { VolumeNumber = 1 } } };

            localWork.ToWorkFile().ConsumerData.Should().BeNullOrEmpty();
        }
    }
}
