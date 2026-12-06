using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicTagDiffFixture
    {
        [Test]
        public void should_return_empty_diff_for_identical_models()
        {
            var model = new ComicTag { Series = "Series Title", Number = "1", PageCount = 24 };
            ComicTagDiff.Diff(model, model).Should().BeEmpty();
        }

        [Test]
        public void should_return_empty_diff_when_old_is_null()
        {
            ComicTagDiff.Diff(null, new ComicTag()).Should().BeEmpty();
        }

        [Test]
        public void should_return_empty_diff_when_new_is_null()
        {
            ComicTagDiff.Diff(new ComicTag(), null).Should().BeEmpty();
        }

        [Test]
        public void should_detect_series_change()
        {
            var diff = ComicTagDiff.Diff(
                new ComicTag { Series = "Old Series" },
                new ComicTag { Series = "New Series" });

            diff.Should().ContainKey("Series");
            diff["Series"].Item1.Should().Be("Old Series");
            diff["Series"].Item2.Should().Be("New Series");
        }

        [Test]
        public void should_detect_number_change()
        {
            var diff = ComicTagDiff.Diff(
                new ComicTag { Number = "1" },
                new ComicTag { Number = "2" });

            diff.Should().ContainKey("Number");
        }

        [Test]
        public void should_detect_volume_change()
        {
            var diff = ComicTagDiff.Diff(
                new ComicTag { Volume = 1 },
                new ComicTag { Volume = 2 });

            diff.Should().ContainKey("Volume");
        }

        [Test]
        public void should_detect_page_count_change()
        {
            var diff = ComicTagDiff.Diff(
                new ComicTag { PageCount = 24 },
                new ComicTag { PageCount = 32 });

            diff.Should().ContainKey("PageCount");
        }

        [Test]
        public void should_detect_community_rating_change_beyond_tolerance()
        {
            var diff = ComicTagDiff.Diff(
                new ComicTag { CommunityRating = 4.0m },
                new ComicTag { CommunityRating = 4.5m });

            diff.Should().ContainKey("CommunityRating");
            diff["CommunityRating"].Item1.Should().Be("4.0");
            diff["CommunityRating"].Item2.Should().Be("4.5");
        }

        [Test]
        public void should_not_detect_community_rating_change_within_tolerance()
        {
            var diff = ComicTagDiff.Diff(
                new ComicTag { CommunityRating = 4.5m },
                new ComicTag { CommunityRating = 4.505m });

            diff.Should().NotContainKey("CommunityRating");
        }

        [Test]
        public void should_treat_whitespace_as_equivalent_to_null()
        {
            var diff = ComicTagDiff.Diff(
                new ComicTag { Publisher = "  " },
                new ComicTag { Publisher = null });

            diff.Should().NotContainKey("Publisher");
        }

        [Test]
        public void should_detect_multiple_simultaneous_changes()
        {
            var diff = ComicTagDiff.Diff(
                new ComicTag { Series = "Old", Number = "1", PageCount = 20 },
                new ComicTag { Series = "New", Number = "2", PageCount = 30 });

            diff.Should().ContainKey("Series");
            diff.Should().ContainKey("Number");
            diff.Should().ContainKey("PageCount");
        }

        [Test]
        public void should_detect_link_change()
        {
            var diff = ComicTagDiff.Diff(
                new ComicTag { Links = new() { "https://a.example/1" } },
                new ComicTag { Links = new() { "https://a.example/1", "https://b.example/2" } });

            diff["Links"].Item1.Should().Be("https://a.example/1");
            diff["Links"].Item2.Should().Be("https://a.example/1, https://b.example/2");
        }

        [Test]
        public void should_not_detect_change_for_same_links()
        {
            ComicTagDiff.Diff(
                new ComicTag { Links = new() { "https://a.example/1" } },
                new ComicTag { Links = new() { "https://a.example/1" } })
                .Should().NotContainKey("Links");
        }
    }
}
