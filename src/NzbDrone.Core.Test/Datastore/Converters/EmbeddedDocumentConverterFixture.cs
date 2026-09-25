using System.Data;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Datastore.Converters;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore.Converters
{
    [TestFixture]
    public class EmbeddedDocumentConverterFixture : CoreTest
    {
        private static string Serialize(ParsedChapterInfo parsedChapterInfo)
        {
            var converter = new EmbeddedDocumentConverter<ParsedChapterInfo>();
            var parameter = new Mock<IDbDataParameter>();
            parameter.SetupProperty(p => p.Value);

            converter.SetValue(parameter.Object, parsedChapterInfo);

            return (string)parameter.Object.Value;
        }

        private static ParsedChapterInfo Deserialize(string json)
        {
            return new EmbeddedDocumentConverter<ParsedChapterInfo>().Parse(json);
        }

        [Test]
        public void should_round_trip_volume_numbers_for_a_multi_volume_pack()
        {
            var parsedChapterInfo = new ParsedChapterInfo
            {
                SeriesTitle = "Series Title",
                VolumeNumbers = [1, 2, 3],
                FullVolume = true
            };

            var json = Serialize(parsedChapterInfo);
            var result = Deserialize(json);

            result.VolumeNumbers.Should().Equal(1, 2, 3);
            result.IsMultiVolume.Should().BeTrue();
        }

        [Test]
        public void should_populate_volume_numbers_from_legacy_volume_number_json()
        {
            var json = "{\"seriesTitle\":\"Series Title\",\"volumeNumber\":2,\"fullVolume\":true}";

            var result = Deserialize(json);

            result.VolumeNumbers.Should().Equal(2);
            result.VolumeNumber.Should().Be(2);
            result.IsMultiVolume.Should().BeFalse();
        }
    }
}
