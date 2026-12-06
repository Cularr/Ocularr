using System.Collections.Generic;
using System.IO;
using FizzWare.NBuilder;
using FluentAssertions;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Extras.Metadata;
using NzbDrone.Core.Extras.Metadata.Consumers.Mylar;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.Extras.Metadata.Consumers.Mylar
{
    [TestFixture]
    public class MylarMetadataFixture : CoreTest<MylarMetadata>
    {
        private Series _series;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                                     .With(s => s.Path = @"C:\Test\Manga\Series Title".AsOsAgnostic())
                                     .With(s => s.Title = "SERIES TITLE")
                                     .With(s => s.Year = 1989)
                                     .With(s => s.Publishers = new List<SeriesPublisher> { new SeriesPublisher { Name = "Lagoon Tide Manga", Type = PublisherType.English }, new SeriesPublisher { Name = "Magenta", Type = PublisherType.Original } })
                                     .With(s => s.Overview = "Tobble.\n\nThe Grey Fencer.")
                                     .With(s => s.ContentRating = "EROTICA")
                                     .With(s => s.Status = SeriesStatusType.Ongoing)
                                     .With(s => s.Images = new List<MediaCover.MediaCover> { new() { CoverType = MediaCoverTypes.Poster, RemoteUrl = "https://images.example/series-title.jpg" } })
                                     .Build();

            Mocker.SetConstant<IMarkdownTextConverter>(new MarkdownTextConverter());

            Subject.Definition = new MetadataDefinition { Settings = new MylarMetadataSettings() };

            GivenWorks(Work(WorkKind.Volume, true), Work(WorkKind.Volume, true), Work(WorkKind.Volume, false), Work(WorkKind.Chapter, true));
        }

        [Test]
        public void should_write_description_text_without_markdown()
        {
            _series.Overview = "**Tobble** is a [mercenary](https://example.com).\n\n*The Grey Fencer.*";

            var metadata = JObject.Parse(Subject.SeriesMetadata(_series, SeriesMetadataReason.Scan).Contents)["metadata"];

            metadata["description_text"].Value<string>().Should().Be("Tobble is a mercenary. The Grey Fencer.");
            metadata["description_formatted"].Value<string>().Should().Be(_series.Overview);
        }

        [Test]
        public void should_write_series_json_readable_by_komga()
        {
            var result = Subject.SeriesMetadata(_series, SeriesMetadataReason.Scan);

            result.RelativePath.Should().Be("series.json");

            var json = JObject.Parse(result.Contents);
            json["version"].Value<string>().Should().Be("1.0.2");

            var metadata = json["metadata"];
            metadata["type"].Value<string>().Should().Be("comicSeries");
            metadata["name"].Value<string>().Should().Be("SERIES TITLE");
            metadata["publisher"].Value<string>().Should().Be("Magenta");
            metadata["year"].Value<int>().Should().Be(1989);
            metadata["comicid"].Value<int>().Should().Be(0);
            metadata["description_text"].Value<string>().Should().Be("Tobble. The Grey Fencer.");
            metadata["description_formatted"].Value<string>().Should().Be("Tobble.\n\nThe Grey Fencer.");
            metadata["booktype"].Value<string>().Should().Be("Print");
            metadata["age_rating"].Value<string>().Should().Be("17+");
            metadata["comic_image"].Value<string>().Should().Be("https://images.example/series-title.jpg");
            metadata["ComicImage"].Value<string>().Should().Be("https://images.example/series-title.jpg");
            metadata["total_issues"].Value<int>().Should().Be(2);
            metadata["publication_run"].Value<string>().Should().Be("1989 - Present");
            metadata["status"].Value<string>().Should().Be("Continuing");
        }

        [TestCase(SeriesStatusType.Completed, "Ended")]
        [TestCase(SeriesStatusType.Cancelled, "Ended")]
        [TestCase(SeriesStatusType.Hiatus, "Continuing")]
        [TestCase(SeriesStatusType.Upcoming, "Continuing")]
        public void should_map_status(SeriesStatusType status, string expected)
        {
            _series.Status = status;

            var json = JObject.Parse(Subject.SeriesMetadata(_series, SeriesMetadataReason.Scan).Contents);

            json["metadata"]["status"].Value<string>().Should().Be(expected);
        }

        [Test]
        public void should_count_chapters_when_series_has_no_volumes()
        {
            GivenWorks(Work(WorkKind.Chapter, true), Work(WorkKind.Chapter, true), Work(WorkKind.Chapter, true));

            var json = JObject.Parse(Subject.SeriesMetadata(_series, SeriesMetadataReason.Scan).Contents);

            json["metadata"]["total_issues"].Value<int>().Should().Be(3);
        }

        [Test]
        public void should_count_magazine_issues()
        {
            GivenWorks(Work(WorkKind.Magazine, true), Work(WorkKind.Magazine, true));

            var json = JObject.Parse(Subject.SeriesMetadata(_series, SeriesMetadataReason.Scan).Contents);

            json["metadata"]["total_issues"].Value<int>().Should().Be(2);
        }

        [Test]
        public void should_not_write_series_json_when_disabled()
        {
            ((MylarMetadataSettings)Subject.Definition.Settings).SeriesMetadata = false;

            Subject.SeriesMetadata(_series, SeriesMetadataReason.Scan).Should().BeNull();
        }

        [Test]
        public void should_use_poster_for_series_image()
        {
            Mocker.GetMock<IMapCoversToLocal>()
                  .Setup(s => s.GetCoverPath(_series.Id, MediaCoverTypes.Poster, null))
                  .Returns(@"C:\Config\MediaCover\1\poster.jpg".AsOsAgnostic());

            var images = Subject.SeriesImages(_series);

            images.Should().ContainSingle();
            images[0].RelativePath.Should().Be("poster.jpg");
        }

        [Test]
        public void should_not_write_image_without_poster()
        {
            _series.Images = new List<MediaCover.MediaCover>();

            Subject.SeriesImages(_series).Should().BeEmpty();
        }

        [TestCase("series.json", MetadataType.SeriesMetadata)]
        [TestCase("poster.jpg", MetadataType.SeriesImage)]
        [TestCase("Poster.PNG", MetadataType.SeriesImage)]
        public void should_find_own_metadata_files(string file, MetadataType type)
        {
            Subject.FindMetadataFile(_series, Path.Combine(_series.Path, file)).Type.Should().Be(type);
        }

        [TestCase("cover.jpg")]
        [TestCase("Series Title v01.cbz")]
        public void should_ignore_other_files(string file)
        {
            Subject.FindMetadataFile(_series, Path.Combine(_series.Path, file)).Should().BeNull();
        }

        [Test]
        public void should_ignore_files_in_subfolders()
        {
            Subject.FindMetadataFile(_series, Path.Combine(_series.Path, "Volume 01", "series.json")).Should().BeNull();
        }

        [TestCase("https://images.example/series-title-v01.jpg", ".jpg")]
        [TestCase("https://images.example/series-title-v01.webp?size=large", ".webp")]
        [TestCase("https://images.example/cover/series-title-v01", ".jpg")]
        public void should_write_volume_cover_next_to_volume_file(string url, string extension)
        {
            var workFile = VolumeFile(url);

            var result = Subject.ChapterImages(_series, workFile);

            result.Should().ContainSingle();
            result[0].RelativePath.Should().Be(Path.Combine("Volume 01", "Series Title v01" + extension));
            result[0].Url.Should().Be(url);
        }

        [Test]
        public void should_not_write_cover_for_chapter_file()
        {
            var workFile = VolumeFile("https://images.example/series-title-v01.jpg");
            workFile.Works.Value[0].Kind = WorkKind.Chapter;

            Subject.ChapterImages(_series, workFile).Should().BeEmpty();
        }

        [Test]
        public void should_not_write_volume_cover_when_disabled()
        {
            ((MylarMetadataSettings)Subject.Definition.Settings).VolumeCovers = false;

            Subject.ChapterImages(_series, VolumeFile("https://images.example/series-title-v01.jpg")).Should().BeEmpty();
        }

        [Test]
        public void should_not_write_volume_cover_without_poster()
        {
            var workFile = VolumeFile("https://images.example/series-title-v01.jpg");
            workFile.Works.Value[0].Images = new List<MediaCover.MediaCover>();

            Subject.ChapterImages(_series, workFile).Should().BeEmpty();
        }

        [Test]
        public void should_not_write_volume_cover_for_folder()
        {
            var workFile = VolumeFile("https://images.example/series-title-v01.jpg");

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(Path.Combine(_series.Path, workFile.RelativePath)))
                  .Returns(true);

            Subject.ChapterImages(_series, workFile).Should().BeEmpty();
        }

        [Test]
        public void should_find_volume_cover()
        {
            var folder = Path.Combine(_series.Path, "Volume 01");

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetFiles(folder, false))
                  .Returns(new[] { Path.Combine(folder, "Series Title v01.cbz"), Path.Combine(folder, "Series Title v01.jpg") });

            var metadata = Subject.FindMetadataFile(_series, Path.Combine(folder, "Series Title v01.jpg"));

            metadata.Type.Should().Be(MetadataType.ChapterImage);
            metadata.RelativePath.Should().Be(Path.Combine("Volume 01", "Series Title v01.jpg"));
        }

        [Test]
        public void should_not_find_image_without_volume_file()
        {
            var folder = Path.Combine(_series.Path, "Volume 01");

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetFiles(folder, false))
                  .Returns(new[] { Path.Combine(folder, "Series Title v01.cbz"), Path.Combine(folder, "scan.jpg") });

            Subject.FindMetadataFile(_series, Path.Combine(folder, "scan.jpg")).Should().BeNull();
        }

        private WorkFile VolumeFile(string url)
        {
            return new WorkFile
            {
                Id = 1,
                SeriesId = _series.Id,
                RelativePath = Path.Combine("Volume 01", "Series Title v01.cbz"),
                Works = new List<Work>
                {
                    new() { Kind = WorkKind.Volume, VolumeNumber = 1, Images = new List<MediaCover.MediaCover> { new() { CoverType = MediaCoverTypes.Poster, RemoteUrl = url } } }
                }
            };
        }

        private void GivenWorks(params Work[] works)
        {
            var seriesWorks = new SeriesWorks();
            seriesWorks.Works.AddRange(works);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(_series.Id))
                  .Returns(seriesWorks);
        }

        private static Work Work(WorkKind kind, bool inEdition)
        {
            return new Work { Kind = kind, InEdition = inEdition, CountType = WorkCountType.Main };
        }
    }
}
