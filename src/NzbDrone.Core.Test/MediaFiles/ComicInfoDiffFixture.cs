using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicInfoDiffFixture
    {
        [Test]
        public void should_return_empty_diff_for_identical_models()
        {
            var model = new ComicInfoModel { Series = "Naruto", Number = "1", PageCount = 24 };
            ComicInfoDiff.Diff(model, model).Should().BeEmpty();
        }

        [Test]
        public void should_return_empty_diff_when_old_is_null()
        {
            ComicInfoDiff.Diff(null, new ComicInfoModel()).Should().BeEmpty();
        }

        [Test]
        public void should_return_empty_diff_when_new_is_null()
        {
            ComicInfoDiff.Diff(new ComicInfoModel(), null).Should().BeEmpty();
        }

        [Test]
        public void should_detect_series_change()
        {
            var diff = ComicInfoDiff.Diff(
                new ComicInfoModel { Series = "Old Series" },
                new ComicInfoModel { Series = "New Series" });

            diff.Should().ContainKey("Series");
            diff["Series"].Item1.Should().Be("Old Series");
            diff["Series"].Item2.Should().Be("New Series");
        }

        [Test]
        public void should_detect_number_change()
        {
            var diff = ComicInfoDiff.Diff(
                new ComicInfoModel { Number = "1" },
                new ComicInfoModel { Number = "2" });

            diff.Should().ContainKey("Number");
        }

        [Test]
        public void should_detect_volume_change()
        {
            var diff = ComicInfoDiff.Diff(
                new ComicInfoModel { Volume = 1 },
                new ComicInfoModel { Volume = 2 });

            diff.Should().ContainKey("Volume");
        }

        [Test]
        public void should_detect_page_count_change()
        {
            var diff = ComicInfoDiff.Diff(
                new ComicInfoModel { PageCount = 24 },
                new ComicInfoModel { PageCount = 32 });

            diff.Should().ContainKey("PageCount");
        }

        [Test]
        public void should_detect_community_rating_change_beyond_tolerance()
        {
            var diff = ComicInfoDiff.Diff(
                new ComicInfoModel { CommunityRating = 4.0m },
                new ComicInfoModel { CommunityRating = 4.5m });

            diff.Should().ContainKey("CommunityRating");
            diff["CommunityRating"].Item1.Should().Be("4.0");
            diff["CommunityRating"].Item2.Should().Be("4.5");
        }

        [Test]
        public void should_not_detect_community_rating_change_within_tolerance()
        {
            var diff = ComicInfoDiff.Diff(
                new ComicInfoModel { CommunityRating = 4.5m },
                new ComicInfoModel { CommunityRating = 4.505m });

            diff.Should().NotContainKey("CommunityRating");
        }

        [Test]
        public void should_treat_whitespace_as_equivalent_to_null()
        {
            var diff = ComicInfoDiff.Diff(
                new ComicInfoModel { Publisher = "  " },
                new ComicInfoModel { Publisher = null });

            diff.Should().NotContainKey("Publisher");
        }

        [Test]
        public void should_detect_multiple_simultaneous_changes()
        {
            var diff = ComicInfoDiff.Diff(
                new ComicInfoModel { Series = "Old", Number = "1", PageCount = 20 },
                new ComicInfoModel { Series = "New", Number = "2", PageCount = 30 });

            diff.Should().ContainKey("Series");
            diff.Should().ContainKey("Number");
            diff.Should().ContainKey("PageCount");
        }
    }
}
