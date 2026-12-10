using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicTagForeignCopyFixture : ComicTagFixtureBase<ComicTagBuilder>
    {
        private Work _volume;

        [SetUp]
        public void SetupVolume()
        {
            _volume = new Work { Id = 10, Kind = WorkKind.Volume, Number = 1, Isbn = "9784088725093", ReleaseDate = "2020-05-01", Overview = "Volume Overview" };
            _file.Works = new List<Work> { _volume };
            _file.Series.Value.Id = 1;
            _file.Series.Value.Year = 2015;
            _file.Series.Value.Overview = "Series Overview";
            _file.Series.Value.Status = SeriesStatusType.Completed;
            _file.Series.Value.Publishers = new List<SeriesPublisher> { new SeriesPublisher { Name = "Publisher Name", Type = PublisherType.English } };
        }

        private void GivenVolumeEditions(params WorkCollection[] collections)
        {
            var otherVolume = new Work { Id = 11, Kind = WorkKind.Volume, Number = 2 };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(1))
                  .Returns(new SeriesWorks
                  {
                      Works = new List<Work> { _volume, otherVolume },
                      Collections = collections.ToList(),
                      Members = collections.SelectMany(c => new[] { new WorkCollectionMember { CollectionId = c.Id, WorkId = _volume.Id }, new WorkCollectionMember { CollectionId = c.Id, WorkId = otherVolume.Id } }).ToList()
                  });
        }

        [Test]
        public void should_leave_edition_data_out_of_foreign_copy()
        {
            GivenVolumeEditions(new WorkCollection { Id = 5, Language = "ja" });

            var result = BuildComicInfo(_file);

            result.GTIN.Should().BeNull();
            result.Count.Should().BeNull();
            result.Publisher.Should().BeNull();
            result.Summary.Should().BeNull();
            result.Year.Should().BeNull();
            result.Month.Should().BeNull();
            result.Day.Should().BeNull();
        }

        [Test]
        public void should_write_edition_data_of_copy_in_edition_language()
        {
            GivenVolumeEditions(new WorkCollection { Id = 5, Language = "en" });

            var result = BuildComicInfo(_file);

            result.GTIN.Should().Be("9784088725093");
            result.Count.Should().Be(2);
            result.Publisher.Should().Be("Publisher Name");
            result.Summary.Should().Be("Volume Overview");
            result.Year.Should().Be(2020);
        }

        [Test]
        public void should_count_volumes_of_the_file_edition()
        {
            _volume.InEdition = false;
            GivenVolumeEditions(new WorkCollection { Id = 5, Language = "en" });

            BuildComicInfo(_file).Count.Should().Be(2);
        }

        [Test]
        public void should_treat_regional_tag_language_as_foreign_copy()
        {
            _file.Languages = new List<Language> { Language.Unknown };
            _file.MediaInfo.LanguageISO = "de-AT";
            GivenVolumeEditions(new WorkCollection { Id = 5, Language = "en" });

            BuildComicInfo(_file).GTIN.Should().BeNull();
        }

        [Test]
        public void should_count_volumes_of_the_file_edition_when_a_loose_chapter_comes_first()
        {
            _file.Works = new List<Work> { new Work { Id = 12, Kind = WorkKind.Chapter, Number = 0 }, _volume };
            GivenVolumeEditions(new WorkCollection { Id = 5, Language = "en" });

            BuildComicInfo(_file).Count.Should().Be(2);
        }

        [Test]
        public void should_treat_original_language_marker_as_series_original_language()
        {
            _file.Languages = new List<Language> { Language.Original };
            _file.LanguageDetected = true;
            _file.MediaInfo.LanguageISO = null;
            GivenVolumeEditions(new WorkCollection { Id = 5, Language = "en" });

            BuildComicInfo(_file).GTIN.Should().BeNull();
        }

        [Test]
        public void should_prefer_original_language_marker_over_undetermined_embedded_language()
        {
            _file.Languages = new List<Language> { Language.Original };
            _file.LanguageDetected = true;
            _file.MediaInfo.LanguageISO = "und";
            GivenVolumeEditions(new WorkCollection { Id = 5, Language = "en" });

            BuildComicInfo(_file).GTIN.Should().BeNull();
        }
    }
}
