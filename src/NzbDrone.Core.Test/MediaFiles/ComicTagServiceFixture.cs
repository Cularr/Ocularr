using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Extras.Metadata;
using NzbDrone.Core.Extras.Metadata.Consumers.ComicTags;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicTagServiceFixture : ComicTagFixtureBase<ComicTagService>
    {
        [Test]
        public void should_clear_stale_count_when_retagging_ongoing_series()
        {
            _file.Works.Value[0].Kind = WorkKind.Chapter;
            GivenEditionWorks(SeriesStatusType.Ongoing, new Work { Id = 1, Kind = WorkKind.Chapter });
            GivenWritableFile(ComicTagTestFormat.ComicInfo, null);

            var existing = BuildComicInfo(_file);
            existing.Count = 12;
            Mocker.GetMock<IComicArchiveMetadataReader>().Setup(s => s.ExtractComicInfo(_file.Path)).Returns(existing);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveWriter>().Verify(v => v.WriteMetadata(_file.Path, It.Is<ComicInfoModel>(c => c.Count == null), It.IsAny<MetronInfoModel>()), Times.Once());
        }

        [Test]
        public void should_keep_existing_count_when_total_of_ended_series_is_unknown()
        {
            _file.Works.Value[0].Kind = WorkKind.Chapter;
            GivenEditionWorks(SeriesStatusType.Completed);
            GivenWritableFile(ComicTagTestFormat.ComicInfo, null);

            var existing = BuildComicInfo(_file);
            existing.Count = 12;
            existing.Title = "Old title";
            Mocker.GetMock<IComicArchiveMetadataReader>().Setup(s => s.ExtractComicInfo(_file.Path)).Returns(existing);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveWriter>().Verify(v => v.WriteMetadata(_file.Path, It.Is<ComicInfoModel>(c => c.Count == 12), It.IsAny<MetronInfoModel>()), Times.Once());
        }

        [TestCase(false, true)]
        [TestCase(true, false)]
        public void should_keep_unknown_elements_unless_scrubbing(bool scrub, bool kept)
        {
            GivenWritableFile(ComicTagTestFormat.ComicInfo, null);
            GivenComicTags(ComicTagsWriteMode.AllFiles, ComicTagTestFormat.ComicInfo, scrub);

            var existing = BuildComicInfo(_file);
            existing.Title = "Old title";
            existing.OtherElements = new List<XElement> { new XElement("MetronId", "12345") };
            Mocker.GetMock<IComicArchiveMetadataReader>().Setup(s => s.ExtractComicInfo(_file.Path)).Returns(existing);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveWriter>().Verify(v => v.WriteMetadata(_file.Path, It.Is<ComicInfoModel>(c => (c.OtherElements != null) == kept), It.IsAny<MetronInfoModel>()), Times.Once());
        }

        [Test]
        public void should_write_missing_metron_info_when_comic_info_is_current()
        {
            GivenWritableFile(ComicTagTestFormat.Both, null);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveWriter>().Verify(v => v.WriteMetadata(_file.Path, null, It.IsAny<MetronInfoModel>()), Times.Once());
        }

        [Test]
        public void should_rewrite_stale_metron_info_when_comic_info_is_current()
        {
            GivenWritableFile(ComicTagTestFormat.MetronInfo, new MetronInfoModel { Number = "2" });

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveWriter>().Verify(v => v.WriteMetadata(_file.Path, null, It.Is<MetronInfoModel>(m => m.Number == "1")), Times.Once());
        }

        [Test]
        public void should_not_write_when_both_formats_are_current()
        {
            GivenWritableFile(ComicTagTestFormat.Both, new MetronInfoModel { Number = "1" });

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveWriter>().Verify(v => v.WriteMetadata(It.IsAny<string>(), It.IsAny<ComicInfoModel>(), It.IsAny<MetronInfoModel>()), Times.Never());
        }

        [Test]
        public void should_not_write_when_comic_tags_is_disabled_even_when_forced()
        {
            GivenWritableFile(ComicTagTestFormat.Both, null);
            GivenComicTags(null);

            Subject.WriteTags(_file, false, force: true).Should().Be(ComicTagWriteResult.Skipped);

            Mocker.GetMock<IComicArchiveWriter>().Verify(s => s.WriteMetadata(It.IsAny<string>(), It.IsAny<ComicInfoModel>(), It.IsAny<MetronInfoModel>()), Times.Never());
        }

        [Test]
        public void should_keep_metron_info_data_when_adding_comic_info()
        {
            GivenWritableFile(ComicTagTestFormat.ComicInfo, new MetronInfoModel { Number = "1", Characters = new List<MetronInfoResource> { new() { Value = "Guts" } } });
            Mocker.SetConstant<IMetronInfoMapper>(new MetronInfoMapper());
            GivenComicTagServices();
            Mocker.GetMock<IComicArchiveMetadataReader>().Setup(s => s.ExtractComicInfo(_file.Path)).Returns((ComicInfoModel)null);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveWriter>().Verify(s => s.WriteMetadata(_file.Path, It.Is<ComicInfoModel>(c => c.Characters == "Guts"), null), Times.Once());
        }

        [Test]
        public void should_write_tag_changed_by_other_consumer()
        {
            GivenWritableFile(ComicTagTestFormat.ComicInfo, null);

            var consumer = new Mock<IMetadata>();
            consumer.SetupGet(c => c.Definition).Returns(new MetadataDefinition { Id = 2, Enable = true });
            consumer.Setup(c => c.ChapterTags(It.IsAny<Series>(), _file, It.IsAny<ComicTag>()))
                    .Returns<Series, WorkFile, ComicTag>((_, _, tag) =>
                    {
                        tag.Notes = "From plugin";
                        return tag;
                    });

            GivenComicTags(ComicTagsWriteMode.AllFiles, ComicTagTestFormat.ComicInfo, others: consumer.Object);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveWriter>().Verify(s => s.WriteMetadata(_file.Path, It.Is<ComicInfoModel>(c => c.Notes == "From plugin"), null), Times.Once());
        }

        [Test]
        public void should_add_missing_comic_info_when_metron_info_is_current()
        {
            var metronInfo = new MetronInfoModel { Number = "1" };

            GivenWritableFile(ComicTagTestFormat.Both, metronInfo);
            Mocker.GetMock<IMetronInfoMapper>().Setup(s => s.ConvertToComicInfo(metronInfo)).Returns(BuildComicInfo(_file));
            Mocker.GetMock<IComicArchiveMetadataReader>().Setup(s => s.ExtractComicInfo(_file.Path)).Returns((ComicInfoModel)null);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveWriter>().Verify(s => s.WriteMetadata(_file.Path, It.IsNotNull<ComicInfoModel>(), It.IsAny<MetronInfoModel>()), Times.Once());
        }

        [Test]
        public void should_report_written_unchanged_and_skipped_tags()
        {
            GivenWritableFile(ComicTagTestFormat.Both, null);

            Subject.WriteTags(_file, false).Should().Be(ComicTagWriteResult.Written);

            GivenWritableFile(ComicTagTestFormat.Both, new MetronInfoModel { Number = "1" });

            Subject.WriteTags(_file, false).Should().Be(ComicTagWriteResult.Unchanged);

            GivenComicTags(null);

            Subject.WriteTags(_file, false).Should().Be(ComicTagWriteResult.Skipped);
        }

        [Test]
        public void should_report_failed_tag_write()
        {
            GivenWritableFile(ComicTagTestFormat.Both, null);
            Mocker.GetMock<IComicArchiveWriter>()
                  .Setup(s => s.WriteMetadata(It.IsAny<string>(), It.IsAny<ComicInfoModel>(), It.IsAny<MetronInfoModel>()))
                  .Throws(new IOException("Disk full"));

            Subject.WriteTags(_file, false).Should().Be(ComicTagWriteResult.Failed);

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_report_failed_when_archive_cannot_be_inspected()
        {
            GivenWritableFile(ComicTagTestFormat.Both, null);
            Mocker.GetMock<IComicArchiveWriter>()
                  .Setup(s => s.CanWrite(_file.Path))
                  .Throws(new UnauthorizedAccessException("Access denied"));

            Subject.WriteTags(_file, false).Should().Be(ComicTagWriteResult.Failed);

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_preview_readable_files_when_one_archive_cannot_be_inspected()
        {
            var files = GivenRetagFiles(2);
            var unreadable = Path.Combine(files[0].Series.Value.Path, files[0].RelativePath);

            Mocker.GetMock<IComicArchiveWriter>()
                  .Setup(s => s.CanWrite(unreadable))
                  .Throws(new UnauthorizedAccessException("Access denied"));

            var previews = Subject.GetRetagPreviewsBySeries(1);

            previews.Should().ContainSingle().Which.WorkFileId.Should().Be(2);
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_resolve_path_from_series_when_retagging_stored_file()
        {
            GivenWritableFile(ComicTagTestFormat.Both, null);
            var path = _file.Path;
            _file.Path = null;
            _file.Series.Value.Path = Path.GetDirectoryName(path);
            _file.RelativePath = Path.GetFileName(path);

            Subject.WriteTags(_file, false, force: true);

            Mocker.GetMock<IComicArchiveWriter>().Verify(v => v.WriteMetadata(path, It.IsAny<ComicInfoModel>(), It.IsAny<MetronInfoModel>()), Times.Once());
        }

        [Test]
        public void should_write_tags_to_library_file_after_import_move()
        {
            GivenWritableFile(ComicTagTestFormat.Both, null);
            var libraryPath = _file.Path;
            _file.Path = @"C:\downloads\complete\Test Manga v01\Test Manga v01.cbz".AsOsAgnostic();
            _file.Series.Value.Path = Path.GetDirectoryName(libraryPath);
            _file.RelativePath = Path.GetFileName(libraryPath);

            Subject.WriteTags(_file, true, force: true);

            Mocker.GetMock<IComicArchiveWriter>().Verify(v => v.WriteMetadata(libraryPath, It.IsAny<ComicInfoModel>(), It.IsAny<MetronInfoModel>()), Times.Once());
            Mocker.GetMock<IComicArchiveWriter>().Verify(v => v.WriteMetadata(_file.Path, It.IsAny<ComicInfoModel>(), It.IsAny<MetronInfoModel>()), Times.Never());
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
            GivenWritableFile(ComicTagTestFormat.Both, new MetronInfoModel { Number = "6" });
            Mocker.GetMock<IComicArchiveMetadataReader>().Setup(s => s.ExtractComicInfo(_file.Path)).Returns(new ComicInfoModel { Number = "6" });
            Mocker.GetMock<IMetronInfoMapper>()
                  .Setup(s => s.ConvertFromComicInfo(It.IsAny<ComicInfoModel>(), It.IsAny<Series>()))
                  .Returns<ComicInfoModel, Series>((c, _) => new MetronInfoMapper().ConvertFromComicInfo(c));

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveWriter>().Verify(v => v.WriteMetadata(_file.Path, It.Is<ComicInfoModel>(c => c.Number == null), It.IsAny<MetronInfoModel>()), Times.Once());
            Mocker.GetMock<IComicArchiveWriter>().Verify(v => v.WriteMetadata(_file.Path, It.IsAny<ComicInfoModel>(), It.Is<MetronInfoModel>(m => m.Number == null)), Times.Once());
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

            GivenWritableFile(ComicTagTestFormat.MetronInfo, existing);
            Mocker.GetMock<IMetronInfoMapper>()
                  .Setup(s => s.ConvertFromComicInfo(It.IsAny<ComicInfoModel>(), It.IsAny<Series>()))
                  .Returns(() => new MetronInfoModel { Number = "1", CommunityRating = new MetronInfoCommunityRating { AverageRating = 4.5m } });

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveWriter>().Verify(v => v.WriteMetadata(_file.Path, It.IsAny<ComicInfoModel>(), It.Is<MetronInfoModel>(m => m.MangaVolume == "3" && m.CommunityRating.RatingCount == 1250)), Times.Once());
        }

        private void GivenRealMetronInfoMapper(MetronInfoModel existingMetronInfo)
        {
            GivenWritableFile(ComicTagTestFormat.MetronInfo, existingMetronInfo);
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

            Mocker.GetMock<IComicArchiveWriter>().Verify(v => v.WriteMetadata(_file.Path, It.IsAny<ComicInfoModel>(), It.Is<MetronInfoModel>(m => m.Series.Status == "Completed" && m.Series.StartYear == 1970 && m.Series.EndYear == 1975 && m.Series.Summary == "Series overview")), Times.Once());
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

            Mocker.GetMock<IComicArchiveWriter>().Verify(v => v.WriteMetadata(_file.Path, It.IsAny<ComicInfoModel>(), It.Is<MetronInfoModel>(m => m.Series.Status == "Completed" && m.Series.StartYear == 1970 && m.Series.EndYear == 1975 && m.Series.Summary == "Old summary")), Times.Once());
        }

        [Test]
        public void should_refresh_media_info_after_writing_tags()
        {
            GivenWritableFile(ComicTagTestFormat.Both, null);
            Mocker.GetMock<IConfigService>().SetupGet(s => s.EnableMediaInfo).Returns(true);
            Mocker.GetMock<IComicFileInfoReader>().Setup(s => s.RefreshComicInfo(_file.Path, It.IsAny<ComicMediaInfoModel>())).Returns(new ComicMediaInfoModel { Title = "Written" });

            Subject.WriteTags(_file, false);

            _file.MediaInfo.Title.Should().Be("Written");
        }

        [Test]
        public void should_refresh_media_info_from_library_path_while_importing()
        {
            GivenWritableFile(ComicTagTestFormat.Both, null);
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
            GivenWritableFile(ComicTagTestFormat.Both, null);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicFileInfoReader>().Verify(v => v.RefreshComicInfo(It.IsAny<string>(), It.IsAny<ComicMediaInfoModel>()), Times.Never());
        }

        [Test]
        public void should_not_refresh_media_info_when_tags_are_current()
        {
            GivenWritableFile(ComicTagTestFormat.Both, new MetronInfoModel { Number = "1" });
            Mocker.GetMock<IConfigService>().SetupGet(s => s.EnableMediaInfo).Returns(true);

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicFileInfoReader>().Verify(v => v.RefreshComicInfo(It.IsAny<string>(), It.IsAny<ComicMediaInfoModel>()), Times.Never());
        }
    }
}
