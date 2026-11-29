using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Test.Framework;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicPageSamplerFixture : CoreTest<ComicFileInfoReader>
    {
        [SetUp]
        public void GivenReaders()
        {
            Mocker.GivenComicInfoReaders();
        }

        private const string ArchivePath = "/media/manga/volume.cbz";

        [TestCase(3, 0, 2)]
        [TestCase(4, 1, 2)]
        [TestCase(7, 1, 5)]
        [TestCase(8, 1, 6)]
        [TestCase(24, 2, 21)]
        [TestCase(100, 5, 96)]
        [TestCase(163, 5, 159)]
        [TestCase(629, 5, 625)]
        public void should_skip_front_and_back_pages(int count, int first, int last)
        {
            var indices = ComicPageSampler.GetSampleIndices(count);

            indices.First().Should().Be(first);
            indices.Last().Should().Be(last);
        }

        [TestCase(3, 3)]
        [TestCase(7, 5)]
        [TestCase(8, 6)]
        [TestCase(24, 20)]
        [TestCase(56, 48)]
        [TestCase(57, 48)]
        [TestCase(629, 48)]
        public void should_sample_whole_window_up_to_limit(int count, int expected)
        {
            ComicPageSampler.GetSampleIndices(count).Should().HaveCount(expected).And.OnlyHaveUniqueItems().And.BeInAscendingOrder();
        }

        [Test]
        public void should_sample_adjacent_pairs_spread_over_window()
        {
            var indices = ComicPageSampler.GetSampleIndices(629);
            var pairs = indices.Chunk(2).ToList();

            pairs.Should().HaveCount(24);
            pairs.Should().OnlyContain(p => p[1] == p[0] + 1);
            pairs.Zip(pairs.Skip(1), (a, b) => b[0] - a[1]).Should().OnlyContain(gap => gap >= 25 && gap <= 27);
        }

        [Test]
        public void should_never_sample_more_than_limit_and_stay_deterministic()
        {
            for (var count = 0; count <= 2000; count++)
            {
                var indices = ComicPageSampler.GetSampleIndices(count);

                indices.Should().HaveCountLessThanOrEqualTo(ComicPageSampler.MaxSamples);
                indices.Should().NotContain(i => i < 0 || i >= count);
                indices.Should().Equal(ComicPageSampler.GetSampleIndices(count));
            }
        }

        [Test]
        public void should_not_count_unknown_pages_as_color()
        {
            var samples = Enumerable.Range(0, 8)
                .Select(i => new ComicPageSampleModel { PageIndex = i, Width = 1000, Height = 1500, ImageFormat = "Jpeg", ColorProfile = i < 4 ? ComicColorProfile.Grayscale : ComicColorProfile.Unknown })
                .ToList();
            var model = new ComicMediaInfoModel();

            ComicPageSampler.ProcessSamples(samples, model);

            model.ColorProfile.Should().Be(ComicColorProfile.Grayscale);
        }

        [Test]
        public void should_use_median_jpeg_quality_of_story_samples()
        {
            var qualities = new int?[] { 95, 40, 55, null, 75, 90 };
            var samples = qualities
                .Select((q, i) => new ComicPageSampleModel { PageIndex = i, Width = 1000, Height = 1500, ImageFormat = "Jpeg", JpegQuality = q, IsCover = i == 0 })
                .ToList();
            var model = new ComicMediaInfoModel();

            ComicPageSampler.ProcessSamples(samples, model);

            model.JpegQuality.Should().Be(55);
        }

        [Test]
        public void should_not_set_jpeg_quality_when_only_a_minority_of_story_samples_are_jpeg()
        {
            var samples = Enumerable.Range(0, 10)
                .Select(i => new ComicPageSampleModel { PageIndex = i, Width = 1500, Height = 2250, ImageFormat = i == 4 ? "Jpeg" : "Png", JpegQuality = i == 4 ? 40 : null })
                .ToList();
            var model = new ComicMediaInfoModel();

            ComicPageSampler.ProcessSamples(samples, model);

            model.JpegQuality.Should().BeNull();
        }

        [Test]
        public void should_not_set_jpeg_quality_without_jpeg_samples()
        {
            var samples = Enumerable.Range(0, 4)
                .Select(i => new ComicPageSampleModel { PageIndex = i, Width = 1000, Height = 1500, ImageFormat = "Png" })
                .ToList();
            var model = new ComicMediaInfoModel();

            ComicPageSampler.ProcessSamples(samples, model);

            model.JpegQuality.Should().BeNull();
        }

        [Test]
        public void should_reuse_jpeg_quality()
        {
            var previous = new ComicMediaInfoModel { PageCount = 10, ImageWidth = 1000, ImageHeight = 1500, JpegQuality = 75 };
            var model = new ComicMediaInfoModel { PageCount = 10 };

            ComicPageSampler.Reuse(previous, model).Should().BeTrue();

            model.JpegQuality.Should().Be(75);
        }

        [Test]
        public void should_read_sampled_archive_pages_in_one_pass()
        {
            var entries = Enumerable.Range(1, 100).Select(i => $"{i:000}.png").ToList();
            var page = GrayPng();
            var requested = new List<string>();

            Mocker.GetMock<IDiskProvider>().Setup(d => d.FileExists(ArchivePath)).Returns(true);
            Mocker.GetMock<IComicArchiveMetadataReader>().Setup(s => s.ExtractMetadata(ArchivePath)).Returns(new ComicMetadata());
            Mocker.GetMock<IComicArchiveService>().Setup(s => s.GetImageEntries(ArchivePath)).Returns(entries);
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ReadEntries(ArchivePath, It.IsAny<IReadOnlyCollection<string>>()))
                .Returns((string path, IReadOnlyCollection<string> names) =>
                {
                    requested.AddRange(names);
                    return names.Select(n => new ComicArchiveData(n, new MemoryStream(page)));
                });

            var result = Subject.GetComicInfo(ArchivePath);

            result.ColorProfile.Should().Be(ComicColorProfile.Grayscale);
            requested.Should().Equal(ComicPageSampler.GetSampleIndices(100).Select(i => entries[i]));
            Mocker.GetMock<IComicArchiveService>().Verify(s => s.ReadEntries(ArchivePath, It.IsAny<IReadOnlyCollection<string>>()), Times.Once());
        }

        [Test]
        public void should_read_size_of_jpeg_2000_archive_pages()
        {
            var entries = Enumerable.Range(1, 10).Select(i => $"{i:000}.jp2").ToList();
            var page = File.ReadAllBytes(Path.Combine(TestContext.CurrentContext.TestDirectory, "Files", "Comics", "Images", "page.jp2"));

            Mocker.GetMock<IDiskProvider>().Setup(d => d.FileExists(ArchivePath)).Returns(true);
            Mocker.GetMock<IComicArchiveMetadataReader>().Setup(s => s.ExtractMetadata(ArchivePath)).Returns(new ComicMetadata());
            Mocker.GetMock<IComicArchiveService>().Setup(s => s.GetImageEntries(ArchivePath)).Returns(entries);
            Mocker.GetMock<IComicArchiveService>()
                .Setup(s => s.ReadEntries(ArchivePath, It.IsAny<IReadOnlyCollection<string>>()))
                .Returns((string path, IReadOnlyCollection<string> names) => names.Select(n => new ComicArchiveData(n, new MemoryStream(page))));

            var result = Subject.GetComicInfo(ArchivePath);

            result.PageCount.Should().Be(10);
            result.ImageWidth.Should().Be(1988);
            result.ImageHeight.Should().Be(3056);
            result.ImageFormat.Should().Be("JPEG 2000");
            result.ColorProfile.Should().Be(ComicColorProfile.Unknown);
        }

        private static byte[] GrayPng()
        {
            using var image = new Image<Rgb24>(300, 450, new Rgb24(128, 128, 128));
            using var stream = new MemoryStream();
            image.SaveAsPng(stream);

            return stream.ToArray();
        }
    }
}
