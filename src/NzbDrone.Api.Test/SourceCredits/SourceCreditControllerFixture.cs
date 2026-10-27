using System.Collections.Generic;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MetadataSource.Credits;
using NzbDrone.Test.Common;
using Ocularr.Api.V1.SourceCredits;

namespace NzbDrone.Api.Test.SourceCredits
{
    [TestFixture]
    public class SourceCreditControllerFixture : TestBase<SourceCreditController>
    {
        private readonly string _icon = "/appdata/SourceIcons/mangadex.svg".AsOsAgnostic();

        [SetUp]
        public void Setup()
        {
            Subject.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };

            Mocker.GetMock<IConfigFileProvider>().SetupGet(s => s.UrlBase).Returns("/ocularr");

            Mocker.GetMock<ISourceCreditService>()
                  .Setup(s => s.All())
                  .Returns(new List<SourceCredit>
                  {
                      new SourceCredit { Code = "mangadex", Title = "MangaDex", Text = "Uses data from [MangaDex](https://mangadex.org)." },
                      new SourceCredit { Code = "opentome", Title = "OpenTome", Text = "Data from OpenTome." }
                  });

            Mocker.GetMock<ISourceCreditService>().Setup(s => s.GetIconPath("mangadex")).Returns(_icon);
        }

        [Test]
        public void should_list_sources_with_local_icon_urls()
        {
            var resources = Subject.GetAll().Value;

            resources.Should().BeEquivalentTo(new[]
            {
                new { Code = "mangadex", Title = "MangaDex", Text = "Uses data from [MangaDex](https://mangadex.org).", IconUrl = "/ocularr/api/v1/sourcecredit/mangadex/icon" },
                new { Code = "opentome", Title = "OpenTome", Text = "Data from OpenTome.", IconUrl = (string)null }
            });
        }

        [Test]
        public void should_serve_icon_without_running_scripts()
        {
            var result = Subject.GetIcon("mangadex").Result;

            var file = result.Should().BeOfType<PhysicalFileHttpResult>().Subject;
            file.FileName.Should().Be(_icon);
            file.ContentType.Should().Be("image/svg+xml");

            var headers = Subject.Response.Headers;
            headers["X-Content-Type-Options"].ToString().Should().Be("nosniff");
            headers["Content-Security-Policy"].ToString().Should().Be("default-src 'none'; style-src 'unsafe-inline'; sandbox");
        }

        [Test]
        public void should_not_find_missing_icon()
        {
            Subject.GetIcon("opentome").Result.Should().BeOfType<NotFound>();
        }
    }
}
