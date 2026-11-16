using System.Collections.Generic;
using System.IO;
using FizzWare.NBuilder;
using FluentAssertions;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Extras.Metadata;
using NzbDrone.Core.Extras.Metadata.Consumers.Mylar;
using NzbDrone.Core.MediaCover;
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
                                     .With(s => s.Path = @"C:\Test\Manga\Berserk".AsOsAgnostic())
                                     .With(s => s.Title = "BERSERK")
                                     .With(s => s.Year = 1989)
                                     .With(s => s.Publishers = new List<SeriesPublisher> { new SeriesPublisher { Name = "Dark Horse Manga", Type = PublisherType.English }, new SeriesPublisher { Name = "Hakusensha", Type = PublisherType.Original } })
                                     .With(s => s.Overview = "Guts.\n\nThe Black Swordsman.")
                                     .With(s => s.ContentRating = "EROTICA")
                                     .With(s => s.Status = SeriesStatusType.Ongoing)
                                     .With(s => s.Images = new List<MediaCover.MediaCover> { new() { CoverType = MediaCoverTypes.Poster, RemoteUrl = "https://images.example/berserk.jpg" } })
                                     .Build();

            Subject.Definition = new MetadataDefinition { Settings = new MylarMetadataSettings() };

            GivenWorks(Work(WorkKind.Volume, true), Work(WorkKind.Volume, true), Work(WorkKind.Volume, false), Work(WorkKind.Chapter, true));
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
            metadata["name"].Value<string>().Should().Be("BERSERK");
            metadata["publisher"].Value<string>().Should().Be("Hakusensha");
            metadata["year"].Value<int>().Should().Be(1989);
            metadata["comicid"].Value<int>().Should().Be(0);
            metadata["description_text"].Value<string>().Should().Be("Guts. The Black Swordsman.");
            metadata["description_formatted"].Value<string>().Should().Be("Guts.\n\nThe Black Swordsman.");
            metadata["booktype"].Value<string>().Should().Be("Print");
            metadata["age_rating"].Value<string>().Should().Be("17+");
            metadata["comic_image"].Value<string>().Should().Be("https://images.example/berserk.jpg");
            metadata["ComicImage"].Value<string>().Should().Be("https://images.example/berserk.jpg");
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
        [TestCase("Berserk v01.cbz")]
        public void should_ignore_other_files(string file)
        {
            Subject.FindMetadataFile(_series, Path.Combine(_series.Path, file)).Should().BeNull();
        }

        [Test]
        public void should_ignore_files_in_subfolders()
        {
            Subject.FindMetadataFile(_series, Path.Combine(_series.Path, "Volume 01", "series.json")).Should().BeNull();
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
