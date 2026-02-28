using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class SceneCheckerFixture
    {
        [TestCase("Series.Title.v04.Ch.013.Helen.Keller.The.Musical.ScanHD.Digital-GC")]
        [TestCase("Series.Title.v07.Ch.002.720p.Digital-pcsyndicate")]
        [TestCase("Series.Title.2009.v05.C006.Baby.Shower.ScanHD.Digital-iT00NZ")]
        [TestCase("Series.Title.v04.c017.720p.Scan-DIMENSION")]
        [TestCase("Series.Title.v04.ScanHD.Scan-DIMENSION")]
        public void should_return_true_for_scene_names(string title)
        {
            SceneChecker.IsSceneTitle(title).Should().BeTrue();
        }

        [TestCase("v08.Ch.005 - Virtual In-Stanity [Digital-270p]")]
        [TestCase("v08.Ch.005 - Virtual In-Stanity.With.Dots [Digital-ScanHD]")]
        [TestCase("Something")]
        [TestCase("86de66b7ef385e2fa56a3e41b98481ea1658bfab")]
        [TestCase("Series.Title.v04.Ch.017.ScanHD.Scan", Description = "no group")]
        [TestCase("v04.Ch.017.1080p.Scan-DIMENSION", Description = "no series title")]
        [TestCase("Series.Title.v04.Ch.017-DIMENSION", Description = "no quality")]
        [TestCase("Series.Title.ScanHD.Scan-DIMENSION", Description = "no chapter")]
        public void should_return_false_for_non_scene_names(string title)
        {
            SceneChecker.IsSceneTitle(title).Should().BeFalse();
        }
    }
}
