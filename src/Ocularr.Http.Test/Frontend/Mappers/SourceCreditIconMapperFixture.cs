using System;
using System.IO;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MetadataSource.Credits;
using NzbDrone.Test.Common;
using Ocularr.Http.Frontend.Mappers;

namespace Ocularr.Http.Test.Frontend.Mappers
{
    [TestFixture]
    public class SourceCreditIconMapperFixture : TestBase<SourceCreditIconMapper>
    {
        private readonly string _iconFolder = @"C:\appdata\SourceIcons".AsOsAgnostic();
        private readonly string _icon = @"C:\appdata\SourceIcons\mangadex.svg".AsOsAgnostic();

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<ISourceCreditService>().SetupGet(s => s.IconFolder).Returns(_iconFolder);
            Mocker.GetMock<ISourceCreditService>().Setup(s => s.GetIconPath("mangadex")).Returns(_icon);
        }

        [TestCase("/SourceIcons/mangadex")]
        [TestCase("/sourceicons/mangadex")]
        public void should_handle_source_icon_paths(string resourceUrl)
        {
            Subject.CanHandle(resourceUrl).Should().BeTrue();
        }

        [TestCase("/MediaCover/1/poster.jpg")]
        [TestCase("/api/v1/sourcecredit/mangadex/icon")]
        public void should_not_handle_other_paths(string resourceUrl)
        {
            Subject.CanHandle(resourceUrl).Should().BeFalse();
        }

        [Test]
        public void should_not_be_claimed_by_index_html_mapper()
        {
            Mocker.Resolve<IndexHtmlMapper>().CanHandle("/SourceIcons/mangadex").Should().BeFalse();
        }

        [Test]
        public void should_not_be_claimed_by_static_resource_mapper()
        {
            Mocker.Resolve<StaticResourceMapper>().CanHandle("/SourceIcons/unknown.js").Should().BeFalse();
        }

        [Test]
        public void should_serve_icon_without_running_scripts()
        {
            var folder = Path.Combine(TempFolder, "SourceIcons");
            var icon = Path.Combine(folder, "mangadex.svg");
            Directory.CreateDirectory(folder);
            File.WriteAllText(icon, "<svg xmlns=\"http://www.w3.org/2000/svg\"/>");

            Mocker.GetMock<ISourceCreditService>().SetupGet(s => s.IconFolder).Returns(folder);
            Mocker.GetMock<ISourceCreditService>().Setup(s => s.GetIconPath("mangadex")).Returns(icon);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(icon, It.IsAny<StringComparison>())).Returns(true);

            var context = new DefaultHttpContext();
            var result = Subject.GetResponse(context, "/SourceIcons/mangadex").Result as Microsoft.AspNetCore.Mvc.FileStreamResult;

            result.Should().NotBeNull();
            result.FileStream.Dispose();
            result.ContentType.Should().Be("image/svg+xml");
            context.Response.Headers["X-Content-Type-Options"].ToString().Should().Be("nosniff");
            context.Response.Headers["Content-Security-Policy"].ToString().Should().Be("default-src 'none'; style-src 'unsafe-inline'; sandbox");
        }

        [Test]
        public void should_map_to_icon_from_source_credit_service()
        {
            Subject.Map("/SourceIcons/mangadex").Should().Be(_icon);
        }

        [Test]
        public void should_not_map_unknown_icon()
        {
            Subject.Map("/SourceIcons/unknown").Should().BeNull();
        }
    }
}
