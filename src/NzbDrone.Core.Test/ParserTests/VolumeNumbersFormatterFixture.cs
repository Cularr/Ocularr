using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class VolumeNumbersFormatterFixture
    {
        [TestCase(new[] { 2 }, "Volume 2")]
        [TestCase(new[] { 2, 2 }, "Volume 2")]
        [TestCase(new[] { 1, 2, 3 }, "Volumes 1-3")]
        [TestCase(new[] { 3, 1, 2 }, "Volumes 1-3")]
        [TestCase(new[] { 1, 3, 5 }, "Volumes 1, 3, 5")]
        public void should_format_volume_numbers(int[] volumeNumbers, string expected)
        {
            VolumeNumbersFormatter.Format(volumeNumbers).Should().Be(expected);
        }

        [TestCase(new[] { 2 }, "Volume 02")]
        [TestCase(new[] { 1, 2 }, "Volumes 01-02")]
        [TestCase(new[] { 1, 3 }, "Volumes 01, 03")]
        public void should_format_volume_numbers_with_number_format(int[] volumeNumbers, string expected)
        {
            VolumeNumbersFormatter.Format(volumeNumbers, "00").Should().Be(expected);
        }
    }
}
