using System.Collections.Generic;
using System.IO;
using System.Net;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Notifications.LANraragi;

namespace NzbDrone.Core.Test.NotificationTests.LANraragi
{
    [TestFixture]
    public class LANraragiServiceFixture : LANraragiServiceFixtureBase
    {
        [Test]
        public void should_use_sha1_of_the_first_512000_bytes_as_archive_id()
        {
            var id = GivenFile(1);

            Subject.Sync(_settings, _series);

            Mocker.GetMock<ILANraragiProxy>().Verify(v => v.UpdateMetadata(_settings, id, "Sousou no Frieren Vol. 1", "series:Sousou no Frieren, group:Kanehito Yamada, date_added:1553537258", null), Times.Once());
        }

        [Test]
        public void should_hash_whole_file_when_smaller_than_512000_bytes()
        {
            var id = GivenFile(1, 300000);

            Subject.Sync(_settings, _series);

            Mocker.GetMock<ILANraragiProxy>().Verify(v => v.GetMetadata(_settings, id), Times.Once());
        }

        [Test]
        public void should_not_update_unchanged_metadata()
        {
            var id = GivenFile(1, tags: "series:Sousou no Frieren, group:Kanehito Yamada, date_added:1553537258");
            Mocker.GetMock<ILANraragiProxy>()
                  .Setup(s => s.GetMetadata(_settings, id))
                  .Returns(new LANraragiMetadataResource { Id = id, Title = "Sousou no Frieren Vol. 1", Tags = "series:Sousou no Frieren, group:Kanehito Yamada, date_added:1553537258" });

            Subject.Sync(_settings, _series);

            Mocker.GetMock<ILANraragiProxy>().Verify(v => v.UpdateMetadata(It.IsAny<LANraragiSettings>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_not_update_tags_stored_without_spaces()
        {
            var id = GivenFile(1);
            Mocker.GetMock<ILANraragiProxy>()
                  .Setup(s => s.GetMetadata(_settings, id))
                  .Returns(new LANraragiMetadataResource { Id = id, Title = "Sousou no Frieren Vol. 1", Tags = "series:Sousou no Frieren,group:Kanehito Yamada,date_added:1553537258" });

            Subject.Sync(_settings, _series);

            Mocker.GetMock<ILANraragiProxy>().Verify(v => v.UpdateMetadata(It.IsAny<LANraragiSettings>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_empty_series_tankoubon_when_no_files_are_left()
        {
            Mocker.GetMock<ILANraragiProxy>()
                  .Setup(s => s.GetTankoubons(_settings))
                  .Returns(new List<LANraragiTankoubonResource> { new() { Id = "TANK_1688616500", Name = "Sousou no Frieren", Tags = SeriesTag, Archives = new List<string> { "28697b96f0ac5858be2614ed10ca47742c9522fd" } } });

            Subject.Sync(_settings, _series);

            Mocker.GetMock<ILANraragiProxy>().Verify(v => v.UpdateTankoubonArchives(_settings, "TANK_1688616500", new List<string>()), Times.Once());
        }

        [Test]
        public void should_not_create_tankoubon_when_no_files_are_left()
        {
            Subject.Sync(_settings, _series);

            Mocker.GetMock<ILANraragiProxy>().Verify(v => v.CreateTankoubon(It.IsAny<LANraragiSettings>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never());
            Mocker.GetMock<ILANraragiProxy>().Verify(v => v.UpdateTankoubonArchives(It.IsAny<LANraragiSettings>(), It.IsAny<string>(), It.IsAny<List<string>>()), Times.Never());
        }

        [Test]
        public void should_keep_tankoubon_when_a_file_is_unreachable()
        {
            GivenFile(1);
            _files.Add(new WorkFile { Id = 2, SeriesId = _series.Id, Path = Path.Combine(TempFolder, "unmounted", "Sousou no Frieren v02.cbz") });
            GivenSeriesTankoubon();

            Subject.Sync(_settings, _series);

            Mocker.GetMock<ILANraragiProxy>().Verify(v => v.UpdateTankoubonArchives(It.IsAny<LANraragiSettings>(), It.IsAny<string>(), It.IsAny<List<string>>()), Times.Never());
        }

        [Test]
        public void should_not_empty_tankoubon_when_all_files_are_unreachable()
        {
            _files.Add(new WorkFile { Id = 1, SeriesId = _series.Id, Path = Path.Combine(TempFolder, "unmounted", "Sousou no Frieren v01.cbz") });
            GivenSeriesTankoubon();

            Subject.Sync(_settings, _series);

            Mocker.GetMock<ILANraragiProxy>().Verify(v => v.UpdateTankoubonArchives(It.IsAny<LANraragiSettings>(), It.IsAny<string>(), It.IsAny<List<string>>()), Times.Never());
        }

        [Test]
        public void should_skip_comic_folders()
        {
            var folder = Path.Combine(TempFolder, "Sousou no Frieren v01");
            Directory.CreateDirectory(folder);
            _files.Add(new WorkFile { Id = 1, SeriesId = _series.Id, Path = folder });

            Subject.Sync(_settings, _series);

            Mocker.GetMock<ILANraragiProxy>().Verify(v => v.GetMetadata(It.IsAny<LANraragiSettings>(), It.IsAny<string>()), Times.Never());
            _sleeps.Should().Be(0);
        }

        [Test]
        public void should_group_series_into_new_tankoubon_in_volume_order()
        {
            var second = GivenFile(2);
            var first = GivenFile(1);

            Subject.Sync(_settings, _series);

            Mocker.GetMock<ILANraragiProxy>().Verify(v => v.CreateTankoubon(_settings, "Sousou no Frieren", SeriesTag), Times.Once());
            Mocker.GetMock<ILANraragiProxy>().Verify(v => v.UpdateTankoubonArchives(_settings, "TANK_1688616437", new List<string> { first, second }), Times.Once());
        }

        [Test]
        public void should_reuse_tankoubon_tagged_with_series()
        {
            var first = GivenFile(1);
            Mocker.GetMock<ILANraragiProxy>()
                  .Setup(s => s.GetTankoubons(_settings))
                  .Returns(new List<LANraragiTankoubonResource>
                  {
                      new() { Id = "TANK_1688616437", Name = "Favourites", Tags = string.Empty },
                      new() { Id = "TANK_1688616500", Name = "Frieren", Tags = "favourite, " + SeriesTag }
                  });

            Subject.Sync(_settings, _series);

            Mocker.GetMock<ILANraragiProxy>().Verify(v => v.CreateTankoubon(It.IsAny<LANraragiSettings>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never());
            Mocker.GetMock<ILANraragiProxy>().Verify(v => v.UpdateTankoubonArchives(_settings, "TANK_1688616500", new List<string> { first }), Times.Once());
        }

        [Test]
        public void should_not_rewrite_tankoubon_with_same_archive_order()
        {
            var first = GivenFile(1);
            var second = GivenFile(2);
            Mocker.GetMock<ILANraragiProxy>()
                  .Setup(s => s.GetTankoubons(_settings))
                  .Returns(new List<LANraragiTankoubonResource> { new() { Id = "TANK_1688616500", Name = "Sousou no Frieren", Tags = SeriesTag, Archives = new List<string> { first, second } } });

            Subject.Sync(_settings, _series);

            Mocker.GetMock<ILANraragiProxy>().Verify(v => v.UpdateTankoubonArchives(It.IsAny<LANraragiSettings>(), It.IsAny<string>(), It.IsAny<List<string>>()), Times.Never());
        }

        [Test]
        public void should_not_take_over_other_tankoubons_with_series_title()
        {
            var first = GivenFile(1);
            Mocker.GetMock<ILANraragiProxy>()
                  .Setup(s => s.GetTankoubons(_settings))
                  .Returns(new List<LANraragiTankoubonResource>
                  {
                      new() { Id = "TANK_1688616500", Name = "Sousou no Frieren", Tags = string.Empty },
                      new() { Id = "TANK_1688616600", Name = "Sousou no Frieren", Tags = "ocularr:0a1b2c3d-4e5f-4a6b-8c7d-9e0f1a2b3c4d" }
                  });

            Subject.Sync(_settings, _series);

            Mocker.GetMock<ILANraragiProxy>().Verify(v => v.CreateTankoubon(_settings, "Sousou no Frieren", SeriesTag), Times.Once());
            Mocker.GetMock<ILANraragiProxy>().Verify(v => v.UpdateTankoubonArchives(_settings, "TANK_1688616437", new List<string> { first }), Times.Once());
            Mocker.GetMock<ILANraragiProxy>().Verify(v => v.UpdateTankoubonArchives(_settings, It.IsIn("TANK_1688616500", "TANK_1688616600"), It.IsAny<List<string>>()), Times.Never());
        }

        [Test]
        public void should_sort_chapter_bundles_by_first_chapter()
        {
            var fourth = GivenFile(4, number: "4");
            var bundle = GivenFile(1, number: "1-3");

            Subject.Sync(_settings, _series);

            Mocker.GetMock<ILANraragiProxy>().Verify(v => v.UpdateTankoubonArchives(_settings, "TANK_1688616437", new List<string> { bundle, fourth }), Times.Once());
        }

        [Test]
        public void should_not_group_when_disabled()
        {
            _settings.GroupSeries = false;
            GivenFile(1);

            Subject.Sync(_settings, _series);

            Mocker.GetMock<ILANraragiProxy>().Verify(v => v.UpdateTankoubonArchives(It.IsAny<LANraragiSettings>(), It.IsAny<string>(), It.IsAny<List<string>>()), Times.Never());
        }

        [Test]
        public void should_not_clean_database_by_default()
        {
            Subject.Sync(_settings, _series);
            Subject.ScanAllLibraries(_settings);

            Mocker.GetMock<ILANraragiProxy>().Verify(v => v.CleanDatabase(It.IsAny<LANraragiSettings>()), Times.Never());
        }

        [Test]
        public void should_clean_database_when_enabled()
        {
            _settings.CleanDatabase = true;

            Subject.Sync(_settings, _series);

            Mocker.GetMock<ILANraragiProxy>().Verify(v => v.CleanDatabase(_settings), Times.Once());
        }

        [Test]
        public void should_rescan_when_scanning_all_libraries()
        {
            Subject.ScanAllLibraries(_settings);

            Mocker.GetMock<ILANraragiProxy>().Verify(v => v.Rescan(_settings), Times.Once());
        }

        [Test]
        public void should_clean_after_rescan_when_enabled()
        {
            _settings.CleanDatabase = true;

            Subject.ScanAllLibraries(_settings);

            Mocker.GetMock<ILANraragiProxy>().Verify(v => v.Rescan(_settings), Times.Once());
            Mocker.GetMock<ILANraragiProxy>().Verify(v => v.CleanDatabase(_settings), Times.Once());
        }

        [Test]
        public void should_report_invalid_api_key()
        {
            var request = new HttpRequest("http://localhost:3000/api/shinobu");
            Mocker.GetMock<ILANraragiProxy>()
                  .Setup(s => s.Test(_settings))
                  .Throws(new HttpException(new HttpResponse(request, new HttpHeader(), string.Empty, HttpStatusCode.Unauthorized)));

            Subject.Test(_settings).PropertyName.Should().Be("ApiKey");
        }

        [Test]
        public void should_count_series_with_comic_folders()
        {
            var other = Builder<Series>.CreateNew().With(s => s.Id = 8).Build();
            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesBySeriesIds(It.IsAny<List<int>>()))
                  .Returns(new List<WorkFile>
                  {
                      new() { SeriesId = 7, MediaInfo = new() { ContainerFormat = "folder" } },
                      new() { SeriesId = 7, MediaInfo = new() { ContainerFormat = "folder" } },
                      new() { SeriesId = 8, MediaInfo = new() { ContainerFormat = "cbz" } },
                      new() { SeriesId = 8 }
                  });

            Subject.GetComicFolderSeries(new List<Series> { _series, other }).Should().BeEquivalentTo(new[] { _series });
        }
    }
}
