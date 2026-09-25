using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Blocklisting;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.History;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Qualities
{
    [TestFixture]
    public class QualityProfileRankIntegrationFixture : DbTest
    {
        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IQualityProfileRepository>(Mocker.Resolve<QualityProfileRepository>());
            Mocker.SetConstant<IQualityProfileRankRepository>(Mocker.Resolve<QualityProfileRankRepository>());
            Mocker.SetConstant<IQualityProfileRankService>(Mocker.Resolve<QualityProfileRankService>());
            Mocker.SetConstant<IQualityProfileService>(Mocker.Resolve<QualityProfileService>());
        }

        [Test]
        public void quality_sort_orders_history_across_two_profiles_by_normalized_score()
        {
            var profileA = AddProfile("A", Quality.HDTV720p, Quality.SDTV, Quality.HDTV720p);
            var profileB = AddProfile("B", Quality.Bluray1080p, Quality.SDTV, Quality.HDTV720p, Quality.WEBDL1080p, Quality.Bluray1080p);

            var seriesA = AddSeries("a", profileA.Id);
            var seriesB = AddSeries("b", profileB.Id);

            var chapterA = AddChapter(seriesA.Id, 1, 1);
            var chapterB1 = AddChapter(seriesB.Id, 1, 1);
            var chapterB2 = AddChapter(seriesB.Id, 1, 2);

            Mocker.SetConstant<IHistoryRepository>(Mocker.Resolve<HistoryRepository>());

            InsertHistory(seriesA.Id, chapterA.Id, Quality.HDTV720p);
            InsertHistory(seriesB.Id, chapterB1.Id, Quality.HDTV720p);
            InsertHistory(seriesB.Id, chapterB2.Id, Quality.Bluray1080p);

            var spec = new PagingSpec<ChapterHistory>
            {
                Page = 1,
                PageSize = 10,
                SortKey = "quality",
                SortDirection = SortDirection.Ascending
            };

            var result = Mocker.Resolve<IHistoryRepository>().GetPaged(spec, null, null);

            var rows = result.Records
                .Select(r => (seriesId: r.SeriesId, qualityId: r.Quality.Quality.Id))
                .ToList();

            rows.Should().HaveCount(3);
            rows[0].Should().Be((seriesB.Id, Quality.HDTV720p.Id));
            rows.Skip(1).Should().Contain((seriesA.Id, Quality.HDTV720p.Id));
            rows.Skip(1).Should().Contain((seriesB.Id, Quality.Bluray1080p.Id));
        }

        [Test]
        public void quality_sort_orders_blocklist_across_two_profiles_by_normalized_score()
        {
            var profileA = AddProfile("A", Quality.HDTV720p, Quality.SDTV, Quality.HDTV720p);
            var profileB = AddProfile("B", Quality.Bluray1080p, Quality.SDTV, Quality.HDTV720p, Quality.WEBDL1080p, Quality.Bluray1080p);

            var seriesA = AddSeries("a", profileA.Id);
            var seriesB = AddSeries("b", profileB.Id);

            InsertBlocklist(seriesA.Id, Quality.HDTV720p);
            InsertBlocklist(seriesB.Id, Quality.HDTV720p);
            InsertBlocklist(seriesB.Id, Quality.Bluray1080p);

            var spec = new PagingSpec<Blocklist>
            {
                Page = 1,
                PageSize = 10,
                SortKey = "quality",
                SortDirection = SortDirection.Ascending
            };

            var result = Mocker.Resolve<BlocklistRepository>().GetPaged(spec);

            var rows = result.Records
                .Select(b => (seriesId: b.SeriesId, qualityId: b.Quality.Quality.Id))
                .ToList();

            rows.Should().HaveCount(3);
            rows[0].Should().Be((seriesB.Id, Quality.HDTV720p.Id));
            rows.Skip(1).Should().Contain((seriesA.Id, Quality.HDTV720p.Id));
            rows.Skip(1).Should().Contain((seriesB.Id, Quality.Bluray1080p.Id));
        }

        [Test]
        public void quality_sort_orders_cutoff_unmet_by_normalized_score()
        {
            var profile = AddProfile("A", Quality.Bluray1080p, Quality.SDTV, Quality.HDTV720p, Quality.WEBDL1080p, Quality.Bluray1080p);
            var series = AddSeries("a", profile.Id);

            var sdFile = InsertChapterFile(Quality.SDTV);
            var hdFile = InsertChapterFile(Quality.HDTV720p);
            var webFile = InsertChapterFile(Quality.WEBDL1080p);

            AddChapter(series.Id, 1, 1, sdFile.Id);
            AddChapter(series.Id, 1, 2, hdFile.Id);
            AddChapter(series.Id, 1, 3, webFile.Id);

            var qualitiesBelowCutoff = new List<QualitiesBelowCutoff>
            {
                new(profile.Id, new[] { Quality.SDTV.Id, Quality.HDTV720p.Id, Quality.WEBDL1080p.Id })
            };

            var spec = new PagingSpec<Chapter>
            {
                Page = 1,
                PageSize = 10,
                SortKey = "quality",
                SortDirection = SortDirection.Ascending
            };

            var result = Mocker.Resolve<ChapterRepository>().ChaptersWhereCutoffUnmet(spec, qualitiesBelowCutoff, false);

            result.Records.Select(e => e.ChapterFileId)
                  .Should().Equal(sdFile.Id, hdFile.Id, webFile.Id);
        }

        private QualityProfile AddProfile(string name, Quality cutoff, params Quality[] qualities)
        {
            var profile = new QualityProfile
            {
                Name = name,
                Cutoff = cutoff.Id,
                Items = qualities.Select(q => new QualityProfileQualityItem { Quality = q, Allowed = true }).ToList()
            };

            Mocker.Resolve<IQualityProfileService>().Add(profile);

            return profile;
        }

        private Series AddSeries(string slug, int profileId)
        {
            var series = new Series
            {
                Title = slug,
                CleanTitle = slug,
                SortTitle = slug,
                TitleSlug = slug,
                Path = $"/series/{slug}",
                TvdbId = RandomNumber,
                QualityProfileId = profileId
            };

            series.Id = Db.Insert(series).Id;

            return series;
        }

        private Chapter AddChapter(int seriesId, int volumeNumber, int chapterNumber, int chapterFileId = 0)
        {
            var chapter = new Chapter
            {
                SeriesId = seriesId,
                VolumeNumber = volumeNumber,
                ChapterNumber = chapterNumber,
                Title = $"s{volumeNumber}e{chapterNumber}",
                ChapterFileId = chapterFileId,
                Monitored = true,
                ReleaseDateUtc = DateTime.UtcNow.AddDays(-1)
            };

            chapter.Id = Db.Insert(chapter).Id;

            return chapter;
        }

        private ChapterFile InsertChapterFile(Quality quality)
        {
            return Mocker.Resolve<MediaFileRepository>().Insert(new ChapterFile
            {
                RelativePath = $"file-{quality.Id}",
                Quality = new QualityModel(quality),
                Languages = new List<Language> { Language.English }
            });
        }

        private void InsertHistory(int seriesId, int chapterId, Quality quality)
        {
            Mocker.Resolve<IHistoryRepository>().Insert(new ChapterHistory
            {
                SeriesId = seriesId,
                ChapterId = chapterId,
                SourceTitle = "test",
                Date = DateTime.UtcNow,
                Quality = new QualityModel(quality),
                EventType = ChapterHistoryEventType.Grabbed,
                Languages = new List<Language> { Language.English }
            });
        }

        private void InsertBlocklist(int seriesId, Quality quality)
        {
            Mocker.Resolve<BlocklistRepository>().Insert(new Blocklist
            {
                SeriesId = seriesId,
                ChapterIds = new List<int>(),
                SourceTitle = "test",
                Quality = new QualityModel(quality),
                Date = DateTime.UtcNow,
                Languages = new List<Language> { Language.English }
            });
        }
    }
}
