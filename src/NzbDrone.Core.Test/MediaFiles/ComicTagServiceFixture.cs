using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicTagServiceFixture : CoreTest<ComicTagService>
    {
        private WorkFile _file;

        [SetUp]
        public void Setup()
        {
            _file = new WorkFile
            {
                Series = new Series { Title = "Test Manga", OriginalLanguage = Language.Japanese },
                Works = new List<Work> { new Work { Number = 1 } },
                Languages = new List<Language> { Language.English },
                MediaInfo = new ComicMediaInfoModel { LanguageISO = "en" }
            };

            Mocker.GetMock<ILinkedWorkFileService>()
                  .Setup(s => s.FindCopies(It.IsAny<WorkFile>()))
                  .Returns(new List<WorkFile>());
        }

        [TestCase("2002-05-14", "2002-05-14", 2002, 5, 14)]
        [TestCase("2002-05", "2002-05-31", 2002, 5, null)]
        [TestCase("2002", "2002-12-31", 2002, null, null)]
        public void should_only_write_known_release_date_parts(string releaseDate, string releaseDateUtc, int? year, int? month, int? day)
        {
            _file.Series.Value.Year = 1998;
            _file.Works.Value[0].ReleaseDate = releaseDate;
            _file.Works.Value[0].ReleaseDateUtc = DateTime.ParseExact(releaseDateUtc, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);

            var result = Subject.GetChapterMetadata(_file);

            result.Year.Should().Be(year);
            result.Month.Should().Be(month);
            result.Day.Should().Be(day);
        }

        [Test]
        public void should_write_translated_file_language_instead_of_series_original_language()
        {
            var result = Subject.GetChapterMetadata(_file);

            result.LanguageISO.Should().Be("en");
            _file.Series.Value.OriginalLanguage.Should().Be(Language.Japanese);
        }

        [Test]
        public void should_use_file_language_when_embedded_language_is_missing()
        {
            _file.MediaInfo.LanguageISO = null;

            var result = Subject.GetChapterMetadata(_file);

            result.LanguageISO.Should().Be("en");
        }

        [Test]
        public void should_preserve_embedded_language_when_file_language_is_unknown()
        {
            _file.Languages = new List<Language> { Language.Unknown };

            var result = Subject.GetChapterMetadata(_file);

            result.LanguageISO.Should().Be("en");
        }

        [Test]
        public void should_write_japanese_for_a_japanese_file()
        {
            _file.Languages = new List<Language> { Language.Japanese };
            _file.MediaInfo.LanguageISO = "ja";

            var result = Subject.GetChapterMetadata(_file);

            result.LanguageISO.Should().Be("ja");
        }

        private void GivenEditions(params WorkCollection[] collections)
        {
            _file.Series.Value.Id = 1;
            _file.Works.Value[0].Id = 10;
            _file.Languages = new List<Language> { Language.Unknown };
            _file.MediaInfo.LanguageISO = null;

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(1))
                  .Returns(new SeriesWorks
                  {
                      Works = _file.Works.Value.ToList(),
                      Collections = collections.ToList(),
                      Members = collections.Select(c => new WorkCollectionMember { CollectionId = c.Id, WorkId = 10 }).ToList()
                  });
        }

        private void GivenEditionWorks(SeriesStatusType status, params Work[] works)
        {
            _file.Series.Value.Id = 1;
            _file.Series.Value.Status = status;

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(1))
                  .Returns(new SeriesWorks { Works = works.ToList() });
        }

        [Test]
        public void should_write_edition_chapter_total_as_count_for_completed_series()
        {
            _file.Works.Value[0].Kind = WorkKind.Chapter;

            GivenEditionWorks(SeriesStatusType.Completed,
                new Work { Id = 1, Kind = WorkKind.Chapter },
                new Work { Id = 2, Kind = WorkKind.Chapter },
                new Work { Id = 3, Kind = WorkKind.Chapter, CountType = WorkCountType.Extra },
                new Work { Id = 4, Kind = WorkKind.Chapter, InEdition = false },
                new Work { Id = 5, Kind = WorkKind.Volume });

            Subject.GetChapterMetadata(_file).Count.Should().Be(2);
        }

        [Test]
        public void should_write_edition_volume_total_as_count_for_volume_file()
        {
            _file.Works.Value[0].Kind = WorkKind.Volume;

            GivenEditionWorks(SeriesStatusType.Cancelled,
                new Work { Id = 1, Kind = WorkKind.Chapter },
                new Work { Id = 5, Kind = WorkKind.Volume },
                new Work { Id = 6, Kind = WorkKind.Volume, InEdition = false });

            Subject.GetChapterMetadata(_file).Count.Should().Be(1);
        }

        [Test]
        public void should_not_write_count_for_ongoing_series()
        {
            _file.Works.Value[0].Kind = WorkKind.Chapter;

            GivenEditionWorks(SeriesStatusType.Ongoing, new Work { Id = 1, Kind = WorkKind.Chapter });

            Subject.GetChapterMetadata(_file).Count.Should().BeNull();
        }

        [Test]
        public void should_use_edition_language_when_file_language_is_unknown()
        {
            GivenEditions(new WorkCollection { Id = 5, Language = "de" });

            Subject.GetChapterMetadata(_file).LanguageISO.Should().Be("de");
        }

        [Test]
        public void should_prefer_selected_edition_language()
        {
            GivenEditions(new WorkCollection { Id = 5, Language = "de" }, new WorkCollection { Id = 6, Language = "fr" });
            _file.Series.Value.SelectedCollectionId = 6;

            Subject.GetChapterMetadata(_file).LanguageISO.Should().Be("fr");
        }

        [Test]
        public void should_fall_back_to_series_language_without_edition_language()
        {
            GivenEditions(new WorkCollection { Id = 5 });

            Subject.GetChapterMetadata(_file).LanguageISO.Should().Be("ja");
        }

        [Test]
        public void should_clear_stale_count_when_retagging_ongoing_series()
        {
            _file.Works.Value[0].Kind = WorkKind.Chapter;
            GivenEditionWorks(SeriesStatusType.Ongoing, new Work { Id = 1, Kind = WorkKind.Chapter });
            GivenWritableFile(WriteComicTagsFormat.ComicInfo, null);

            var existing = Subject.GetChapterMetadata(_file);
            existing.Count = 12;
            Mocker.GetMock<IComicArchiveService>().Setup(s => s.ExtractComicInfo(_file.Path)).Returns(existing);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveService>().Verify(v => v.WriteMetadata(_file.Path, It.Is<ComicInfoModel>(c => c.Count == null), It.IsAny<MetronInfoModel>()), Times.Once());
        }

        [Test]
        public void should_keep_existing_count_when_total_of_ended_series_is_unknown()
        {
            _file.Works.Value[0].Kind = WorkKind.Chapter;
            GivenEditionWorks(SeriesStatusType.Completed);
            GivenWritableFile(WriteComicTagsFormat.ComicInfo, null);

            var existing = Subject.GetChapterMetadata(_file);
            existing.Count = 12;
            existing.Title = "Old title";
            Mocker.GetMock<IComicArchiveService>().Setup(s => s.ExtractComicInfo(_file.Path)).Returns(existing);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveService>().Verify(v => v.WriteMetadata(_file.Path, It.Is<ComicInfoModel>(c => c.Count == 12), It.IsAny<MetronInfoModel>()), Times.Once());
        }

        [TestCase(false, true)]
        [TestCase(true, false)]
        public void should_keep_unknown_elements_unless_scrubbing(bool scrub, bool kept)
        {
            GivenWritableFile(WriteComicTagsFormat.ComicInfo, null);
            Mocker.GetMock<IConfigService>().SetupGet(s => s.ScrubComicTags).Returns(scrub);

            var existing = Subject.GetChapterMetadata(_file);
            existing.Title = "Old title";
            existing.OtherElements = new List<XElement> { new XElement("MetronId", "12345") };
            Mocker.GetMock<IComicArchiveService>().Setup(s => s.ExtractComicInfo(_file.Path)).Returns(existing);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveService>().Verify(v => v.WriteMetadata(_file.Path, It.Is<ComicInfoModel>(c => (c.OtherElements != null) == kept), It.IsAny<MetronInfoModel>()), Times.Once());
        }

        private void GivenWritableFile(WriteComicTagsFormat format, MetronInfoModel existingMetronInfo)
        {
            _file.Path = @"C:\library\Test Manga\Chapter 1.cbz".AsOsAgnostic();

            Mocker.SetConstant<IMetronInfoXmlWriter>(new MetronInfoXmlWriter());

            Mocker.GetMock<IConfigService>().SetupGet(s => s.WriteComicTags).Returns(WriteComicTagsType.AllFiles);
            Mocker.GetMock<IConfigService>().SetupGet(s => s.WriteComicTagsFormat).Returns(format);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(_file.Path)).Returns(true);
            Mocker.GetMock<IComicArchiveService>().Setup(s => s.CanWrite(_file.Path)).Returns(true);
            Mocker.GetMock<IComicArchiveService>().Setup(s => s.ExtractComicInfo(_file.Path)).Returns(Subject.GetChapterMetadata(_file));
            Mocker.GetMock<IComicArchiveService>().Setup(s => s.ExtractMetronInfo(_file.Path)).Returns(existingMetronInfo);

            Mocker.GetMock<IMetronInfoMapper>()
                  .Setup(s => s.ConvertFromComicInfo(It.IsAny<ComicInfoModel>(), It.IsAny<Series>()))
                  .Returns(() => new MetronInfoModel { Number = "1" });
        }

        [Test]
        public void should_write_missing_metron_info_when_comic_info_is_current()
        {
            GivenWritableFile(WriteComicTagsFormat.Both, null);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveService>().Verify(v => v.WriteMetadata(_file.Path, null, It.IsAny<MetronInfoModel>()), Times.Once());
        }

        [Test]
        public void should_rewrite_stale_metron_info_when_comic_info_is_current()
        {
            GivenWritableFile(WriteComicTagsFormat.MetronInfo, new MetronInfoModel { Number = "2" });

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveService>().Verify(v => v.WriteMetadata(_file.Path, null, It.Is<MetronInfoModel>(m => m.Number == "1")), Times.Once());
        }

        [Test]
        public void should_not_write_when_both_formats_are_current()
        {
            GivenWritableFile(WriteComicTagsFormat.Both, new MetronInfoModel { Number = "1" });

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveService>().Verify(v => v.WriteMetadata(It.IsAny<string>(), It.IsAny<ComicInfoModel>(), It.IsAny<MetronInfoModel>()), Times.Never());
        }

        [Test]
        public void should_report_written_unchanged_and_skipped_tags()
        {
            GivenWritableFile(WriteComicTagsFormat.Both, null);

            Subject.WriteTags(_file, false).Should().Be(ComicTagWriteResult.Written);

            GivenWritableFile(WriteComicTagsFormat.Both, new MetronInfoModel { Number = "1" });

            Subject.WriteTags(_file, false).Should().Be(ComicTagWriteResult.Unchanged);

            Mocker.GetMock<IConfigService>().SetupGet(s => s.WriteComicTags).Returns(WriteComicTagsType.No);

            Subject.WriteTags(_file, false).Should().Be(ComicTagWriteResult.Skipped);
        }

        [Test]
        public void should_report_failed_tag_write()
        {
            GivenWritableFile(WriteComicTagsFormat.Both, null);
            Mocker.GetMock<IComicArchiveService>()
                  .Setup(s => s.WriteMetadata(It.IsAny<string>(), It.IsAny<ComicInfoModel>(), It.IsAny<MetronInfoModel>()))
                  .Throws(new IOException("Disk full"));

            Subject.WriteTags(_file, false).Should().Be(ComicTagWriteResult.Failed);

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_report_failed_when_archive_cannot_be_inspected()
        {
            GivenWritableFile(WriteComicTagsFormat.Both, null);
            Mocker.GetMock<IComicArchiveService>()
                  .Setup(s => s.CanWrite(_file.Path))
                  .Throws(new UnauthorizedAccessException("Access denied"));

            Subject.WriteTags(_file, false).Should().Be(ComicTagWriteResult.Failed);

            ExceptionVerification.ExpectedErrors(1);
        }

        private List<WorkFile> GivenRetagFiles(int count, params int[] failing)
        {
            GivenWritableFile(WriteComicTagsFormat.ComicInfo, null);

            var series = new Series { Id = 1, Title = "Test Manga", Path = @"C:\library\Test Manga".AsOsAgnostic() };
            var files = Enumerable.Range(1, count).Select(i => new WorkFile
            {
                Id = i,
                SeriesId = 1,
                Series = series,
                RelativePath = $"Chapter {i}.cbz",
                Works = new List<Work> { new Work { Number = i } },
                Languages = new List<Language> { Language.English },
                MediaInfo = new ComicMediaInfoModel { LanguageISO = "en" }
            }).ToList();

            Mocker.GetMock<ISeriesService>().Setup(s => s.GetSeries(1)).Returns(series);
            Mocker.GetMock<IMediaFileService>().Setup(s => s.Get(It.IsAny<IEnumerable<int>>())).Returns(files);
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesBySeries(1)).Returns(files);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(It.IsAny<string>())).Returns(true);
            Mocker.GetMock<IComicArchiveService>().Setup(s => s.CanWrite(It.IsAny<string>())).Returns(true);
            Mocker.GetMock<IComicArchiveService>()
                  .Setup(s => s.WriteMetadata(It.IsAny<string>(), It.IsAny<ComicInfoModel>(), It.IsAny<MetronInfoModel>()))
                  .Callback<string, ComicInfoModel, MetronInfoModel>((path, _, _) =>
                  {
                      if (failing.Any(f => path.EndsWith($"Chapter {f}.cbz")))
                      {
                          throw new IOException("Disk full");
                      }
                  });

            return files;
        }

        [Test]
        public void should_preview_readable_files_when_one_archive_cannot_be_inspected()
        {
            var files = GivenRetagFiles(2);
            var unreadable = Path.Combine(files[0].Series.Value.Path, files[0].RelativePath);

            Mocker.GetMock<IComicArchiveService>()
                  .Setup(s => s.CanWrite(unreadable))
                  .Throws(new UnauthorizedAccessException("Access denied"));

            var previews = Subject.GetRetagPreviewsBySeries(1);

            previews.Should().ContainSingle().Which.WorkFileId.Should().Be(2);
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_fail_retag_command_when_a_file_fails()
        {
            var files = GivenRetagFiles(3, 2);

            Assert.Throws<CommandFailedException>(() => Subject.Execute(new RetagWorkFilesCommand { SeriesId = 1, Files = files.Select(f => f.Id).ToList() }));

            Mocker.GetMock<IComicArchiveService>().Verify(v => v.WriteMetadata(It.IsAny<string>(), It.IsAny<ComicInfoModel>(), It.IsAny<MetronInfoModel>()), Times.Exactly(3));
            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_stop_retag_after_five_consecutive_failures()
        {
            GivenRetagFiles(7, 1, 2, 3, 4, 5, 6, 7);

            Assert.Throws<CommandFailedException>(() => Subject.Execute(new RetagSeriesCommand { SeriesIds = new List<int> { 1 } }));

            Mocker.GetMock<IComicArchiveService>().Verify(v => v.WriteMetadata(It.IsAny<string>(), It.IsAny<ComicInfoModel>(), It.IsAny<MetronInfoModel>()), Times.Exactly(5));
            ExceptionVerification.ExpectedErrors(5);
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_complete_retag_command_when_all_files_are_written()
        {
            var files = GivenRetagFiles(3);

            Subject.Execute(new RetagWorkFilesCommand { SeriesId = 1, Files = files.Select(f => f.Id).ToList() });

            Mocker.GetMock<IComicArchiveService>().Verify(v => v.WriteMetadata(It.IsAny<string>(), It.IsAny<ComicInfoModel>(), It.IsAny<MetronInfoModel>()), Times.Exactly(3));
        }

        [Test]
        public void should_resolve_path_from_series_when_retagging_stored_file()
        {
            GivenWritableFile(WriteComicTagsFormat.Both, null);
            var path = _file.Path;
            _file.Path = null;
            _file.Series.Value.Path = Path.GetDirectoryName(path);
            _file.RelativePath = Path.GetFileName(path);

            Subject.WriteTags(_file, false, force: true);

            Mocker.GetMock<IComicArchiveService>().Verify(v => v.WriteMetadata(path, It.IsAny<ComicInfoModel>(), It.IsAny<MetronInfoModel>()), Times.Once());
        }

        [Test]
        public void should_write_tags_to_library_file_after_import_move()
        {
            GivenWritableFile(WriteComicTagsFormat.Both, null);
            var libraryPath = _file.Path;
            _file.Path = @"C:\downloads\complete\Test Manga v01\Test Manga v01.cbz".AsOsAgnostic();
            _file.Series.Value.Path = Path.GetDirectoryName(libraryPath);
            _file.RelativePath = Path.GetFileName(libraryPath);

            Subject.WriteTags(_file, true, force: true);

            Mocker.GetMock<IComicArchiveService>().Verify(v => v.WriteMetadata(libraryPath, It.IsAny<ComicInfoModel>(), It.IsAny<MetronInfoModel>()), Times.Once());
            Mocker.GetMock<IComicArchiveService>().Verify(v => v.WriteMetadata(_file.Path, It.IsAny<ComicInfoModel>(), It.IsAny<MetronInfoModel>()), Times.Never());
        }

        [Test]
        public void should_tag_volume_file_with_volume_and_fallback_title()
        {
            _file.Works = new List<Work> { new Work { Kind = WorkKind.Volume, Number = 5 } };
            _file.VolumeNumber = 5;

            var result = Subject.GetChapterMetadata(_file);

            result.Volume.Should().Be(5);
            result.Number.Should().BeNull();
            result.Title.Should().Be("Volume 5");
        }

        [Test]
        public void should_tag_untitled_chapter_with_fallback_title()
        {
            _file.Works = new List<Work> { new Work { Kind = WorkKind.Chapter, Number = 7.5m } };

            var result = Subject.GetChapterMetadata(_file);

            result.Number.Should().Be("7.5");
            result.Title.Should().Be("Chapter 7.5");
        }

        [Test]
        public void should_write_split_part_into_chapter_number()
        {
            _file.Works = new List<Work> { new Work { Kind = WorkKind.Chapter, Number = 5 } };
            _file.IsSplitPart = true;
            _file.SplitPart = 2;
            _file.SplitTotal = 3;

            var result = Subject.GetChapterMetadata(_file);

            result.Number.Should().Be("5.2");
            result.Title.Should().Be("Chapter 5 (Part 2 of 3)");
        }

        [Test]
        public void should_not_write_empty_split_total()
        {
            _file.Works = new List<Work> { new Work { Kind = WorkKind.Chapter, Number = 5 } };
            _file.IsSplitPart = true;
            _file.SplitPart = 2;

            var result = Subject.GetChapterMetadata(_file);

            result.Number.Should().Be("5.2");
            result.Title.Should().Be("Chapter 5 (Part 2)");
        }

        [Test]
        public void should_not_write_publisher_when_language_is_unknown()
        {
            _file.Series.Value.OriginalLanguage = Language.Unknown;
            _file.Series.Value.Publishers = new List<SeriesPublisher> { new SeriesPublisher { Name = "Shueisha", Type = PublisherType.Original } };
            _file.Languages = new List<Language>();

            Subject.GetChapterMetadata(_file).Publisher.Should().BeNull();
        }

        [TestCase("English", "VIZ Media")]
        [TestCase("Japanese", "Shueisha")]
        [TestCase("Spanish", null)]
        public void should_write_publisher_of_the_file_language(string language, string expected)
        {
            _file.Series.Value.Publishers = new List<SeriesPublisher>
            {
                new SeriesPublisher { Name = "Devir", Type = PublisherType.Other },
                new SeriesPublisher { Name = "Shueisha", Type = PublisherType.Original },
                new SeriesPublisher { Name = "VIZ Media", Type = PublisherType.English }
            };
            _file.Languages = new List<Language> { language == "English" ? Language.English : language == "Japanese" ? Language.Japanese : Language.Spanish };

            Subject.GetChapterMetadata(_file).Publisher.Should().Be(expected);
        }

        [TestCase("Japanese", false, "YesAndRightToLeft")]
        [TestCase("Japanese", true, null)]
        [TestCase("Korean", false, null)]
        public void should_default_japanese_series_to_right_to_left(string language, bool webtoon, string expected)
        {
            _file.Series.Value.OriginalLanguage = language == "Japanese" ? Language.Japanese : Language.Korean;
            _file.MediaInfo = new ComicMediaInfoModel { IsWebtoon = webtoon };

            Subject.GetChapterMetadata(_file).Manga.Should().Be(expected);
        }

        [Test]
        public void should_write_volume_as_metron_manga_volume()
        {
            var metron = new MetronInfoMapper().ConvertFromComicInfo(new ComicInfoModel { Series = "Test", Volume = 5, Number = "12", Manga = "YesAndRightToLeft" });

            metron.MangaVolume.Should().Be("5");
            metron.Series.Volume.Should().BeNull();
            metron.Number.Should().Be("12");
        }

        [Test]
        public void should_clear_stale_number_when_retagging_volume_file()
        {
            _file.Works = new List<Work> { new Work { Kind = WorkKind.Volume, Number = 6 } };
            GivenWritableFile(WriteComicTagsFormat.Both, new MetronInfoModel { Number = "6" });
            Mocker.GetMock<IComicArchiveService>().Setup(s => s.ExtractComicInfo(_file.Path)).Returns(new ComicInfoModel { Number = "6" });
            Mocker.GetMock<IMetronInfoMapper>()
                  .Setup(s => s.ConvertFromComicInfo(It.IsAny<ComicInfoModel>(), It.IsAny<Series>()))
                  .Returns<ComicInfoModel, Series>((c, _) => new MetronInfoMapper().ConvertFromComicInfo(c));

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveService>().Verify(v => v.WriteMetadata(_file.Path, It.Is<ComicInfoModel>(c => c.Number == null), It.IsAny<MetronInfoModel>()), Times.Once());
            Mocker.GetMock<IComicArchiveService>().Verify(v => v.WriteMetadata(_file.Path, It.IsAny<ComicInfoModel>(), It.Is<MetronInfoModel>(m => m.Number == null)), Times.Once());
        }

        [Test]
        public void should_keep_existing_manga_volume_and_rating_count_when_merging_metron_info()
        {
            var existing = new MetronInfoModel
            {
                Number = "2",
                MangaVolume = "3",
                CommunityRating = new MetronInfoCommunityRating { AverageRating = 4.5m, RatingCount = 1250 }
            };

            GivenWritableFile(WriteComicTagsFormat.MetronInfo, existing);
            Mocker.GetMock<IMetronInfoMapper>()
                  .Setup(s => s.ConvertFromComicInfo(It.IsAny<ComicInfoModel>(), It.IsAny<Series>()))
                  .Returns(() => new MetronInfoModel { Number = "1", CommunityRating = new MetronInfoCommunityRating { AverageRating = 4.5m } });

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveService>().Verify(v => v.WriteMetadata(_file.Path, It.IsAny<ComicInfoModel>(), It.Is<MetronInfoModel>(m => m.MangaVolume == "3" && m.CommunityRating.RatingCount == 1250)), Times.Once());
        }

        private void GivenRealMetronInfoMapper(MetronInfoModel existingMetronInfo)
        {
            GivenWritableFile(WriteComicTagsFormat.MetronInfo, existingMetronInfo);
            Mocker.GetMock<IMetronInfoMapper>()
                  .Setup(s => s.ConvertFromComicInfo(It.IsAny<ComicInfoModel>(), It.IsAny<Series>()))
                  .Returns<ComicInfoModel, Series>((c, s) => new MetronInfoMapper().ConvertFromComicInfo(c, s));
        }

        [Test]
        public void should_write_series_status_years_and_summary_to_metron_info()
        {
            GivenEditionWorks(SeriesStatusType.Completed);
            _file.Series.Value.FirstReleased = new DateTime(1970, 3, 1, 0, 0, 0, DateTimeKind.Utc);
            _file.Series.Value.LastReleased = new DateTime(1975, 6, 1, 0, 0, 0, DateTimeKind.Utc);
            _file.Series.Value.Overview = "Series overview";
            GivenRealMetronInfoMapper(null);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveService>().Verify(v => v.WriteMetadata(_file.Path, It.IsAny<ComicInfoModel>(), It.Is<MetronInfoModel>(m => m.Series.Status == "Completed" && m.Series.StartYear == 1970 && m.Series.EndYear == 1975 && m.Series.Summary == "Series overview")), Times.Once());
        }

        [Test]
        public void should_keep_existing_series_status_years_and_summary_when_series_has_none()
        {
            var existing = new MetronInfoModel
            {
                Number = "2",
                Series = new MetronInfoSeries { Name = "Test Manga", Status = "Completed", StartYear = 1970, EndYear = 1975, Summary = "Old summary" }
            };

            GivenRealMetronInfoMapper(existing);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveService>().Verify(v => v.WriteMetadata(_file.Path, It.IsAny<ComicInfoModel>(), It.Is<MetronInfoModel>(m => m.Series.Status == "Completed" && m.Series.StartYear == 1970 && m.Series.EndYear == 1975 && m.Series.Summary == "Old summary")), Times.Once());
        }

        [Test]
        public void should_refresh_media_info_after_writing_tags()
        {
            GivenWritableFile(WriteComicTagsFormat.Both, null);
            Mocker.GetMock<IConfigService>().SetupGet(s => s.EnableMediaInfo).Returns(true);
            Mocker.GetMock<IComicFileInfoReader>().Setup(s => s.RefreshComicInfo(_file.Path, It.IsAny<ComicMediaInfoModel>())).Returns(new ComicMediaInfoModel { Title = "Written" });

            Subject.WriteTags(_file, false);

            _file.MediaInfo.Title.Should().Be("Written");
        }

        [Test]
        public void should_refresh_media_info_from_library_path_while_importing()
        {
            GivenWritableFile(WriteComicTagsFormat.Both, null);
            var libraryPath = _file.Path;
            _file.Series.Value.Path = Path.GetDirectoryName(libraryPath);
            _file.RelativePath = Path.GetFileName(libraryPath);
            _file.Path = @"C:\downloads\Chapter 1.cbz".AsOsAgnostic();
            Mocker.GetMock<IConfigService>().SetupGet(s => s.EnableMediaInfo).Returns(true);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicFileInfoReader>().Verify(v => v.RefreshComicInfo(libraryPath, It.IsAny<ComicMediaInfoModel>()), Times.Once());
        }

        [Test]
        public void should_not_refresh_media_info_when_disabled()
        {
            GivenWritableFile(WriteComicTagsFormat.Both, null);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicFileInfoReader>().Verify(v => v.RefreshComicInfo(It.IsAny<string>(), It.IsAny<ComicMediaInfoModel>()), Times.Never());
        }

        [Test]
        public void should_not_refresh_media_info_when_tags_are_current()
        {
            GivenWritableFile(WriteComicTagsFormat.Both, new MetronInfoModel { Number = "1" });
            Mocker.GetMock<IConfigService>().SetupGet(s => s.EnableMediaInfo).Returns(true);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicFileInfoReader>().Verify(v => v.RefreshComicInfo(It.IsAny<string>(), It.IsAny<ComicMediaInfoModel>()), Times.Never());
        }
    }
}
