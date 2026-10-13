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

        [TestCase("Solo Leveling (Novel) [Yen Press] [LuCaZ]")]
        [TestCase("Berserk of Gluttony v08 [Audiobook] [Seven Seas Siren] [Stick]")]
        [TestCase("Solo Leveling [WN ∼ Complete ch.1-270]")]
        [TestCase("Overlord (Light Novel) v01-14 (Digital)")]
        [TestCase("Mushoku Tensei [LN] v01")]
        [TestCase("Spice and Wolf v01.m4b")]
        [TestCase("Spice and Wolf v01 [MP3]")]
        [TestCase("Spice and Wolf v01 (M4B) (Unabridged)")]
        [TestCase("Spice and Wolf v01 [FLAC]")]
        [TestCase("Spice and Wolf v01.m4a")]
        [TestCase("Spice and Wolf v01.flac")]
        public void should_reject_novels_and_audiobooks(string title)
        {
            IsAccepted(title).Should().BeFalse();
        }

        [TestCase("[SubsPlease] Naruto - 001 [WEBRip] [HEVC]")]
        [TestCase("[SubsPlease] Naruto - 001 (1080p) [ABCD1234].mkv")]
        [TestCase("Naruto 001 x264 AAC")]
        public void should_reject_video_releases(string title)
        {
            IsAccepted(title).Should().BeFalse();
        }

        [TestCase("Solo Leveling v01-07 (2021-2023) (Digital) (LuCaZ)")]
        [TestCase("The Novel's Extra 012 (Digital)")]
        [TestCase("Watchmen (Graphic Novel) (1987) (Digital)")]
        [TestCase("Berserk v42 (2025) (Digital) (LuCaZ)")]
        [TestCase("Lone Wolf and Cub (LNWolf) 01")]
        [TestCase("Berserk v01 (Digital).epub")]
        [TestCase("Berserk v01 (Kindle).azw3")]
        [TestCase("Berserk v01 (Kindle).mobi")]
        [TestCase("Berserk v01 (Digital) [AAC12345].cbz")]
        public void should_accept_comics(string title)
        {
            IsAccepted(title).Should().BeTrue();
        }
    }
}
