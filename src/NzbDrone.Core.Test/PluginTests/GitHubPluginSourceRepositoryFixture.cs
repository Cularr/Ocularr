using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Plugins;

namespace NzbDrone.Core.Test.PluginTests
{
    [TestFixture]
    public class GitHubPluginSourceRepositoryFixture : GitHubPluginSourceFixtureBase
    {
        [Test]
        public void should_use_github_spelling_of_owner_and_name()
        {
            GivenRepository("https://github.com/owner/repo.name");
            GivenReleaseList(Release("v1.0.0", "master", "2026-01-01T00:00:00Z", $"Plugin.{_framework}.zip", repository: "Owner/Repo.Name"));

            Subject.GetLatestRelease();

            Subject.GetPluginKey().Should().Be(new PluginKey("Owner", "Repo.Name"));
        }

        [Test]
        public void should_use_url_spelling_before_releases_are_loaded()
        {
            GivenRepository("https://github.com/owner/repo.name");

            Subject.GetPluginKey().Should().Be(new PluginKey("owner", "repo.name"));
        }

        [Test]
        public void should_keep_url_spelling_when_repository_was_renamed()
        {
            GivenRepository("https://github.com/owner/repo");
            GivenReleaseList(Release("v1.0.0", "master", "2026-01-01T00:00:00Z", $"Plugin.{_framework}.zip", repository: "Owner/Other"));

            Subject.GetLatestRelease();

            Subject.GetPluginKey().Should().Be(new PluginKey("owner", "repo"));
        }

        [Test]
        public void should_return_github_spelling_from_first_release_request()
        {
            GivenRepository("https://github.com/owner/repo.name");
            GivenReleaseList(Release("v1.0.0", "master", "2026-01-01T00:00:00Z", $"Plugin.{_framework}.zip", repository: "Owner/Repo.Name"));

            var release = Subject.GetLatestRelease();

            release.Owner.Should().Be("Owner");
            release.Name.Should().Be("Repo.Name");
            release.Url.Should().Be("https://github.com/Owner/Repo.Name");
        }
    }
}
