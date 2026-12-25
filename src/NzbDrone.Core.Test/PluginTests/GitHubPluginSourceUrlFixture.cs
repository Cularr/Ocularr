using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Plugins.Sources;
using NzbDrone.Core.Plugins.Sources.GitHub;

namespace NzbDrone.Core.Test.PluginTests
{
    [TestFixture]
    public class GitHubPluginSourceUrlFixture : GitHubPluginSourceFixtureBase
    {
        private void GivenStoredRepository(string url, string repository, string storedUrl = null, string storedToken = null)
        {
            GivenRepository(url);
            Subject.Definition.Id = 5;
            GivenReleaseList(Release("v1.0.0", "master", "2026-01-01T00:00:00Z", $"Plugin.{_framework}.zip", repository: repository));

            Mocker.GetMock<IPluginSourceRepository>()
                  .Setup(r => r.Find(5))
                  .Returns(new PluginSourceDefinition
                  {
                      Id = 5,
                      Name = "Test",
                      Implementation = nameof(GitHubPluginSource),
                      Settings = new GitHubPluginSourceSettings { RepositoryUrl = storedUrl ?? url, Token = storedToken }
                  });
        }

        private bool IsStored(PluginSourceDefinition definition, string url, string token)
        {
            return definition.Id == 5 && definition.Settings is GitHubPluginSourceSettings settings && settings.RepositoryUrl == url && settings.Token == token;
        }

        private string RepositoryUrl => ((GitHubPluginSourceSettings)Subject.Definition.Settings).RepositoryUrl;

        [TestCase("https://github.com/owner/repo.name", "https://github.com/Owner/Repo.Name")]
        [TestCase("repo.name@owner", "https://github.com/Owner/Repo.Name")]
        public void should_store_github_spelling_of_repository_url(string url, string expected)
        {
            GivenStoredRepository(url, "Owner/Repo.Name");

            Subject.GetLatestRelease();

            RepositoryUrl.Should().Be(expected);
            Mocker.GetMock<IPluginSourceRepository>().Verify(r => r.UpdateSettings(It.Is<PluginSourceDefinition>(d => d.Id == 5)), Times.Once());
        }

        [TestCase("https://github.com/Owner/Repo.Name", "Owner/Repo.Name")]
        [TestCase("https://github.com/owner/repo", "Owner/Other")]
        public void should_keep_repository_url_when_spelling_matches_or_repository_was_renamed(string url, string repository)
        {
            GivenStoredRepository(url, repository);

            Subject.GetLatestRelease();

            RepositoryUrl.Should().Be(url);
            Mocker.GetMock<IPluginSourceRepository>().Verify(r => r.UpdateSettings(It.IsAny<PluginSourceDefinition>()), Times.Never());
        }

        [Test]
        public void should_store_only_corrected_url_of_stored_settings()
        {
            GivenStoredRepository("https://github.com/owner/repo.name", "Owner/Repo.Name", storedToken: "stored");
            ((GitHubPluginSourceSettings)Subject.Definition.Settings).Token = "edited";

            Subject.GetLatestRelease();

            Mocker.GetMock<IPluginSourceRepository>().Verify(r => r.UpdateSettings(It.Is<PluginSourceDefinition>(d => IsStored(d, "https://github.com/Owner/Repo.Name", "stored"))), Times.Once());
        }

        [Test]
        public void should_not_store_url_when_edited_url_differs_from_stored_url()
        {
            GivenStoredRepository("https://github.com/owner/repo.name", "Owner/Repo.Name", storedUrl: "https://github.com/owner/other");

            Subject.GetLatestRelease();

            RepositoryUrl.Should().Be("https://github.com/Owner/Repo.Name");
            Mocker.GetMock<IPluginSourceRepository>().Verify(r => r.UpdateSettings(It.IsAny<PluginSourceDefinition>()), Times.Never());
        }

        [Test]
        public void should_change_unsaved_repository_url_without_storing_it()
        {
            GivenStoredRepository("https://github.com/owner/repo.name", "Owner/Repo.Name");
            Subject.Definition.Id = 0;

            Subject.GetLatestRelease();

            RepositoryUrl.Should().Be("https://github.com/Owner/Repo.Name");
            Mocker.GetMock<IPluginSourceRepository>().Verify(r => r.UpdateSettings(It.IsAny<PluginSourceDefinition>()), Times.Never());
        }
    }
}
