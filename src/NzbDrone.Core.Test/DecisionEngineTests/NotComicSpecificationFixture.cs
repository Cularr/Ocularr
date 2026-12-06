using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class NotComicSpecificationFixture : CoreTest<NotComicSpecification>
    {
        private bool IsAccepted(string title)
        {
            return Subject.IsSatisfiedBy(new RemoteWork { Release = new ReleaseInfo { Title = title } }, new()).Accepted;
        }

        [TestCase("Series Title (Novel) [Pear Teacup] [LuCaZ]")]
        [TestCase("Series Title v08 [Audiobook] [Seven Oasis Lark] [Stick]")]
        [TestCase("Series Title [WN ∼ Complete ch.1-270]")]
        [TestCase("Series Title (Light Novel) v01-14 (Digital)")]
        [TestCase("Other Series [LN] v01")]
        [TestCase("Series Title v01.m4b")]
        [TestCase("Series Title v01 [MP3]")]
        [TestCase("Series Title v01 (M4B) (Unabridged)")]
        [TestCase("Series Title v01 [FLAC]")]
        [TestCase("Series Title v01.m4a")]
        [TestCase("Series Title v01.flac")]
        public void should_reject_novels_and_audiobooks(string title)
        {
            IsAccepted(title).Should().BeFalse();
        }

        [TestCase("[SubsPlease] Series Title - 001 [WEBRip] [HEVC]")]
        [TestCase("[SubsPlease] Series Title - 001 (1080p) [ABCD1234].mkv")]
        [TestCase("Series Title 001 x264 AAC")]
        public void should_reject_video_releases(string title)
        {
            IsAccepted(title).Should().BeFalse();
        }

        [TestCase("Series Title v01-07 (2021-2023) (Digital) (LuCaZ)")]
        [TestCase("Series Title's 012 (Digital)")]
        [TestCase("Series Title (Graphic Novel) (1987) (Digital)")]
        [TestCase("Series Title v42 (2025) (Digital) (LuCaZ)")]
        [TestCase("Series Title (LNWolf) 01")]
        [TestCase("Series Title v01 (Digital).epub")]
        [TestCase("Series Title v01 (Kindle).azw3")]
        [TestCase("Series Title v01 (Kindle).mobi")]
        [TestCase("Series Title v01 (Digital) [AAC12345].cbz")]
        public void should_accept_comics(string title)
        {
            IsAccepted(title).Should().BeTrue();
        }
    }
}
