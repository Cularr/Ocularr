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
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.Qualities
{
    [TestFixture]
    public class QualityProfileRankIntegrationFixture : DbTest
    {
        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IWorkLinkRepository>(Mocker.Resolve<WorkLinkRepository>());
            Mocker.SetConstant<IQualityProfileRepository>(Mocker.Resolve<QualityProfileRepository>());
            Mocker.SetConstant<IQualityProfileRankRepository>(Mocker.Resolve<QualityProfileRankRepository>());
            Mocker.SetConstant<IQualityProfileRankService>(Mocker.Resolve<QualityProfileRankService>());
            Mocker.SetConstant<IQualityProfileService>(Mocker.Resolve<QualityProfileService>());
        }

        [Test]
        public void quality_sort_orders_history_across_two_profiles_by_normalized_score()
        {
            var profileA = AddProfile("A", Quality.ScanMQ, Quality.ScanLQ, Quality.ScanMQ);
            var profileB = AddProfile("B", Quality.HybridHQ, Quality.ScanLQ, Quality.ScanMQ, Quality.RetailHQ, Quality.HybridHQ);

            var seriesA = AddSeries("a", profileA.Id);
            var seriesB = AddSeries("b", profileB.Id);

            var chapterA = AddChapter(seriesA.Id, 1, 1);
            var chapterB1 = AddChapter(seriesB.Id, 1, 1);
            var chapterB2 = AddChapter(seriesB.Id, 1, 2);

            Mocker.SetConstant<IHistoryRepository>(Mocker.Resolve<HistoryRepository>());

            InsertHistory(seriesA.Id, chapterA.Id, Quality.ScanMQ);
            InsertHistory(seriesB.Id, chapterB1.Id, Quality.ScanMQ);
            InsertHistory(seriesB.Id, chapterB2.Id, Quality.HybridHQ);

            var spec = new PagingSpec<WorkHistory>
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
            rows[0].Should().Be((seriesB.Id, Quality.ScanMQ.Id));
            rows.Skip(1).Should().Contain((seriesA.Id, Quality.ScanMQ.Id));
            rows.Skip(1).Should().Contain((seriesB.Id, Quality.HybridHQ.Id));
        }

        [Test]
        public void quality_sort_orders_blocklist_across_two_profiles_by_normalized_score()
        {
            var profileA = AddProfile("A", Quality.ScanMQ, Quality.ScanLQ, Quality.ScanMQ);
            var profileB = AddProfile("B", Quality.HybridHQ, Quality.ScanLQ, Quality.ScanMQ, Quality.RetailHQ, Quality.HybridHQ);

            var seriesA = AddSeries("a", profileA.Id);
            var seriesB = AddSeries("b", profileB.Id);

            InsertBlocklist(seriesA.Id, Quality.ScanMQ);
            InsertBlocklist(seriesB.Id, Quality.ScanMQ);
            InsertBlocklist(seriesB.Id, Quality.HybridHQ);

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
            rows[0].Should().Be((seriesB.Id, Quality.ScanMQ.Id));
            rows.Skip(1).Should().Contain((seriesA.Id, Quality.ScanMQ.Id));
            rows.Skip(1).Should().Contain((seriesB.Id, Quality.HybridHQ.Id));
        }

        [Test]
        public void quality_sort_orders_cutoff_unmet_by_normalized_score()
        {
            var profile = AddProfile("A", Quality.HybridHQ, Quality.ScanLQ, Quality.ScanMQ, Quality.RetailHQ, Quality.HybridHQ);
            var series = AddSeries("a", profile.Id);

            var sdFile = InsertWorkFile(Quality.ScanLQ);
            var hdFile = InsertWorkFile(Quality.ScanMQ);
            var webFile = InsertWorkFile(Quality.RetailHQ);

            var sdWork = AddChapter(series.Id, 1, 1, sdFile.Id);
            var hdWork = AddChapter(series.Id, 1, 2, hdFile.Id);
            var webWork = AddChapter(series.Id, 1, 3, webFile.Id);

            var qualitiesBelowCutoff = new List<QualitiesBelowCutoff>
            {
                new(profile.Id, new[] { Quality.ScanLQ.Id, Quality.ScanMQ.Id, Quality.RetailHQ.Id })
            };

            var spec = new PagingSpec<Work>
            {
                Page = 1,
                PageSize = 10,
                SortKey = "quality",
                SortDirection = SortDirection.Ascending
            };

            var result = Mocker.Resolve<WorkRepository>().WorksWhereCutoffUnmet(spec, qualitiesBelowCutoff, false);

            result.Records.Select(e => e.Id)
                  .Should().Equal(sdWork.Id, hdWork.Id, webWork.Id);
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
                ForeignSeriesId = Guid.NewGuid(),
                QualityProfileId = profileId
            };

            series.Id = Db.Insert(series).Id;

            return series;
        }

        private Work AddChapter(int seriesId, int volumeNumber, int chapterNumber, int workFileId = 0)
        {
            var chapter = new Work
            {
                SeriesId = seriesId,
                ForeignWorkId = Guid.NewGuid(),
                VolumeNumber = volumeNumber,
                Number = chapterNumber,
                Title = $"s{volumeNumber}e{chapterNumber}",
                FileState = workFileId > 0 ? WorkFileState.Direct : WorkFileState.Missing,
                Monitored = true,
                ReleaseDateUtc = DateTime.UtcNow.AddDays(-1)
            };

            chapter.Id = Db.Insert(chapter).Id;

            if (workFileId > 0)
            {
                Db.Insert(new WorkFileWork { WorkFileId = workFileId, WorkId = chapter.Id });
            }

            return chapter;
        }

        private WorkFile InsertWorkFile(Quality quality)
        {
            return Mocker.Resolve<MediaFileRepository>().Insert(new WorkFile
            {
                RelativePath = $"file-{quality.Id}",
                Quality = new QualityModel(quality),
                Languages = new List<Language> { Language.English }
            });
        }

        private void InsertHistory(int seriesId, int chapterId, Quality quality)
        {
            Mocker.Resolve<IHistoryRepository>().Insert(new WorkHistory
            {
                SeriesId = seriesId,
                WorkId = chapterId,
                SourceTitle = "test",
                Date = DateTime.UtcNow,
                Quality = new QualityModel(quality),
                EventType = WorkHistoryEventType.Grabbed,
                Languages = new List<Language> { Language.English }
            });
        }

        private void InsertBlocklist(int seriesId, Quality quality)
        {
            Mocker.Resolve<BlocklistRepository>().Insert(new Blocklist
            {
                SeriesId = seriesId,
                WorkIds = new List<int>(),
                SourceTitle = "test",
                Quality = new QualityModel(quality),
                Date = DateTime.UtcNow,
                Languages = new List<Language> { Language.English }
            });
        }
    }
}
