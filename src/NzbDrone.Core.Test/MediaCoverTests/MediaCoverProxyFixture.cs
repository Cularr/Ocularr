using System;
using System.Collections.Specialized;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Http;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaCoverTests
{
    [TestFixture]
    public class MediaCoverProxyFixture : CoreTest<MediaCoverProxy>
    {
        private const string Url = "https://images.example.com/2/c/8/49d0bf08af76";

        public static byte[] Jpeg => Pad(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 });
        public static byte[] Png => Pad(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });
        public static byte[] Gif => Pad("GIF89a"u8.ToArray());
        public static byte[] Webp => Pad("RIFF\0\0\0\0WEBPVP8 "u8.ToArray());
        public static byte[] Bmp => Pad(new byte[] { 0x42, 0x4D, 0x3E, 0, 0, 0, 0, 0, 0, 0, 0x36, 0, 0, 0, 0x28, 0 });
        public static byte[] Exe => Pad("MZ"u8.ToArray());
        public static byte[] Html => Pad("<!DOCTYPE html><html>"u8.ToArray());

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<ICacheManager>(new CacheManager());
        }

        private static byte[] Pad(byte[] head)
        {
            var data = new byte[64];
            Array.Copy(head, data, head.Length);
            return data;
        }

        private void GivenResponse(byte[] data, string contentType)
        {
            var headers = new HttpHeader(new NameValueCollection());

            if (contentType != null)
            {
                headers.ContentType = contentType;
            }

            Mocker.GetMock<IHttpClient>()
                  .Setup(c => c.GetAsync(It.IsAny<HttpRequest>(), It.IsAny<CancellationToken>()))
                  .Returns<HttpRequest, CancellationToken>((r, _) => Task.FromResult(new HttpResponse(r, headers, data)));
        }

        private string RegisterAndGetHash()
        {
            var url = Subject.RegisterUrl(Url);

            return url.Split('/')[^2];
        }

        [Test]
        public void should_register_url_without_remote_file_name()
        {
            var url = Subject.RegisterUrl("https://ap-proxy.example.com/proxy.php?url=https://cdn.example.com/cover-1.webp?t=1");

            url.Should().EndWith("/image");
            url.Should().NotContain("proxy.php");
        }

        [TestCase("image/jpeg", "image/jpeg")]
        [TestCase("image/png", "image/png")]
        [TestCase("image/gif", "image/gif")]
        [TestCase("image/webp", "image/webp")]
        public async Task should_return_image_with_detected_content_type(string header, string expected)
        {
            var data = expected switch
            {
                "image/jpeg" => Jpeg,
                "image/png" => Png,
                "image/gif" => Gif,
                _ => Webp
            };

            GivenResponse(data, header);

            var image = await Subject.GetImage(RegisterAndGetHash());

            image.Should().NotBeNull();
            image.ContentType.Should().Be(expected);
            image.Data.Should().Equal(data);
        }

        [Test]
        public async Task should_use_detected_content_type_over_header()
        {
            GivenResponse(Webp, "image/jpeg");

            var image = await Subject.GetImage(RegisterAndGetHash());

            image.ContentType.Should().Be("image/webp");
        }

        [Test]
        public async Task should_accept_bmp()
        {
            GivenResponse(Bmp, "image/bmp");

            var image = await Subject.GetImage(RegisterAndGetHash());

            image.ContentType.Should().Be("image/bmp");
        }

        [Test]
        public async Task should_reject_executable_even_with_image_header()
        {
            GivenResponse(Exe, "image/jpeg");

            var image = await Subject.GetImage(RegisterAndGetHash());

            image.Should().BeNull();
        }

        [Test]
        public async Task should_reject_html_body()
        {
            GivenResponse(Html, "image/png");

            var image = await Subject.GetImage(RegisterAndGetHash());

            image.Should().BeNull();
        }

        [TestCase("application/octet-stream")]
        [TestCase("text/html")]
        [TestCase(null)]
        public async Task should_reject_non_image_content_type_header(string header)
        {
            GivenResponse(Jpeg, header);

            var image = await Subject.GetImage(RegisterAndGetHash());

            image.Should().BeNull();
        }

        [Test]
        public async Task should_reject_empty_body()
        {
            GivenResponse(Array.Empty<byte>(), "image/jpeg");

            var image = await Subject.GetImage(RegisterAndGetHash());

            image.Should().BeNull();
        }
    }
}
