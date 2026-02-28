using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.OrganizerTests
{
    [TestFixture]
    public class CleanFilenameFixture : CoreTest
    {
        [TestCase("Law & Order: Criminal Intent - V10C07 - Icarus [ScanHD]", "Law & Order - Criminal Intent - V10C07 - Icarus [ScanHD]")]
        public void should_replaace_invalid_characters(string name, string expectedName)
        {
            FileNameBuilder.CleanFileName(name).Should().Be(expectedName);
        }

        [TestCase(".hack v01c01", "hack v01c01")]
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
