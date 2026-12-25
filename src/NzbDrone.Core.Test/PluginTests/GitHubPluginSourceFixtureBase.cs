using System;
using System.Net;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Cache;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Http;
using NzbDrone.Core.Plugins.Sources;
using NzbDrone.Core.Plugins.Sources.GitHub;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.PluginTests
{
    public abstract class GitHubPluginSourceFixtureBase : CoreTest<GitHubPluginSource>
    {
        protected string _framework;

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IPlatformInfo>().SetupGet(p => p.Version).Returns(Environment.Version);
            Mocker.SetConstant<ICacheManager>(new CacheManager());
            Mocker.SetConstant<IPluginSourceCache>(Mocker.Resolve<PluginSourceCache>());
            Mocker.SetConstant<IGitHubRepositoryProvider>(Mocker.Resolve<GitHubRepositoryProvider>());
            _framework = $"net{Environment.Version.Major}.0";

            GivenRepository("https://github.com/owner/repo");
        }

        protected void GivenRepository(string url, string branch = null, string token = null)
        {
            Subject.Definition = new PluginSourceDefinition
            {
                Name = "Test",
                Implementation = nameof(GitHubPluginSource),
                Settings = new GitHubPluginSourceSettings { RepositoryUrl = url, Branch = branch, Token = token }
            };
        }

        protected void GivenReleases(string json)
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(c => c.Execute(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), json));
        }

        protected void GivenResponse(HttpHeader headers, HttpStatusCode statusCode)
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(c => c.Execute(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => new HttpResponse(r, headers, "{}", statusCode));
        }

        protected string Release(string tag, string tree, string published, string asset, string body = "", bool draft = false, bool prerelease = false, long id = 1, string repository = "owner/repo")
        {
            return $"{{\"id\":{id},\"html_url\":\"https://github.com/{repository}/releases/tag/{tag}\",\"tag_name\":\"{tag}\",\"target_commitish\":\"{tree}\",\"draft\":{draft.ToString().ToLowerInvariant()},\"prerelease\":{prerelease.ToString().ToLowerInvariant()},\"published_at\":\"{published}\",\"body\":\"{body}\",\"assets\":[{{\"id\":{id},\"name\":\"{asset}\",\"state\":\"uploaded\",\"updated_at\":\"{published}\",\"url\":\"https://api.github.com/repos/{repository}/releases/assets/{id}\",\"browser_download_url\":\"https://example.com/{asset}\"}}]}}";
        }

        protected void GivenReleaseList(params string[] releases)
        {
            GivenReleases("[" + string.Join(",", releases) + "]");
        }
    }
}
