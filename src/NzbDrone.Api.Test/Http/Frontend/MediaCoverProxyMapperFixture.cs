using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.MediaCover;
using Ocularr.Http.Frontend.Mappers;

namespace NzbDrone.Api.Test.Http.Frontend;

[TestFixture]
public class MediaCoverProxyMapperFixture
{
    private Mock<IMediaCoverProxy> _proxy;
    private MediaCoverProxyMapper _subject;

    [SetUp]
    public void Setup()
    {
        _proxy = new Mock<IMediaCoverProxy>();
        _subject = new MediaCoverProxyMapper(_proxy.Object);
    }

    [Test]
    public async Task should_return_image_with_detected_content_type()
    {
        var data = new byte[] { 1, 2, 3 };

        _proxy.Setup(p => p.GetImage("abc123")).ReturnsAsync(new MediaCoverProxyImage(data, "image/webp"));

        var result = await _subject.GetResponse(new DefaultHttpContext(), "/MediaCoverProxy/abc123/image");

        var file = result.Should().BeOfType<FileContentResult>().Subject;
        file.FileContents.Should().Equal(data);
        file.ContentType.Should().Be("image/webp");
    }

    [Test]
    public async Task should_return_not_found_when_proxy_rejects_image()
    {
        _proxy.Setup(p => p.GetImage("abc123")).ReturnsAsync((MediaCoverProxyImage)null);

        var result = await _subject.GetResponse(new DefaultHttpContext(), "/MediaCoverProxy/abc123/image");

        result.Should().BeOfType<StatusCodeResult>().Which.StatusCode.Should().Be(StatusCodes.Status404NotFound);
    }

    [Test]
    public async Task should_not_require_image_file_extension()
    {
        _proxy.Setup(p => p.GetImage("abc123")).ReturnsAsync(new MediaCoverProxyImage(new byte[] { 1 }, "image/jpeg"));

        var result = await _subject.GetResponse(new DefaultHttpContext(), "/MediaCoverProxy/abc123/49d0bf08af76");

        result.Should().BeOfType<FileContentResult>();
    }
}
