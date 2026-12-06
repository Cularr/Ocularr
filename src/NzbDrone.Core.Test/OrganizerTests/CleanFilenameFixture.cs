using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.OrganizerTests
{
    [TestFixture]
    public class CleanFilenameFixture : CoreTest
    {
        [TestCase("Series & Title: Subtitle - V10C07 - Chapter Title [ScanHD]", "Series & Title - Subtitle - V10C07 - Chapter Title [ScanHD]")]
        public void should_replaace_invalid_characters(string name, string expectedName)
        {
            FileNameBuilder.CleanFileName(name).Should().Be(expectedName);
        }

        [TestCase(".seriestitle v01c01", "seriestitle v01c01")]
        public void should_remove_periods_from_start(string name, string expectedName)
        {
            FileNameBuilder.CleanFileName(name).Should().Be(expectedName);
        }

        [TestCase(" Series Title - V01C01 - Chapter Title", "Series Title - V01C01 - Chapter Title")]
        [TestCase("Series Title - V01C01 - Chapter Title ", "Series Title - V01C01 - Chapter Title")]
        public void should_remove_spaces_from_start_and_end(string name, string expectedName)
        {
            FileNameBuilder.CleanFileName(name).Should().Be(expectedName);
        }
    }
}
