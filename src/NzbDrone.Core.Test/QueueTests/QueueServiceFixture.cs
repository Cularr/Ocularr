using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Queue;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.QueueTests
{
    [TestFixture]
    public class QueueServiceFixture : CoreTest<QueueService>
    {
        private List<TrackedDownload> _trackedDownloads;

        [SetUp]
        public void SetUp()
        {
            var downloadClientInfo = Builder<DownloadClientItemClientInfo>.CreateNew().Build();

            var downloadItem = Builder<NzbDrone.Core.Download.DownloadClientItem>.CreateNew()
                                        .With(v => v.RemainingTime = TimeSpan.FromSeconds(10))
                                        .With(v => v.DownloadClientInfo = downloadClientInfo)
                                        .Build();

            var series = Builder<Series>.CreateNew()
                                        .Build();

            var chapters = Builder<Work>.CreateListOfSize(3)
                                        .All()
                                        .With(e => e.SeriesId = series.Id)
                                        .Build();

            var remoteWork = Builder<RemoteWork>.CreateNew()
                                                .With(r => r.Series = series)
                                                .With(r => r.Works = new List<Work>(chapters))
                                                .With(r => r.ParsedWorkInfo = new ParsedWorkInfo())
                                                .Build();

            _trackedDownloads = Builder<TrackedDownload>.CreateListOfSize(1)
                .All()
                .With(v => v.IsTrackable = true)
                .With(v => v.DownloadItem = downloadItem)
                .With(v => v.RemoteWork = remoteWork)
                .Build()
                .ToList();
        }

        [Test]
        public void queue_items_should_have_id()
        {
            Subject.Handle(new TrackedDownloadRefreshedEvent(_trackedDownloads));

            var queue = Subject.GetQueue();

            queue.Should().HaveCount(1);

            queue.All(v => v.Id > 0).Should().BeTrue();
        }

        private SeriesWorks GivenBoundChapters(params int[] volumeIds)
        {
            var seriesWorks = new SeriesWorks();
            var remoteWork = _trackedDownloads.Single().RemoteWork;

            seriesWorks.Works.AddRange(remoteWork.Works);

            foreach (var volumeId in volumeIds)
            {
                seriesWorks.Works.Add(new Work { Id = volumeId, Kind = WorkKind.Volume });
                seriesWorks.Bindings.AddRange(remoteWork.Works.Select(w => new WorkBinding { ParentWorkId = volumeId, ChildWorkId = w.Id }));
            }

            remoteWork.Works.ForEach(w => w.Kind = WorkKind.Chapter);
            remoteWork.SeriesWorks = seriesWorks;

            return seriesWorks;
        }

        [Test]
        public void should_list_every_volume_of_queued_chapters()
        {
            GivenBoundChapters(40, 70);

            Subject.Handle(new TrackedDownloadRefreshedEvent(_trackedDownloads));

            Subject.GetQueue().Single().VolumeWorkIds.Should().BeEquivalentTo(new[] { 40, 70 });
        }

        [Test]
        public void should_list_queued_volumes_themselves()
        {
            var seriesWorks = GivenBoundChapters();
            var remoteWork = _trackedDownloads.Single().RemoteWork;

            remoteWork.Works.ForEach(w => w.Kind = WorkKind.Volume);

            Subject.Handle(new TrackedDownloadRefreshedEvent(_trackedDownloads));

            Subject.GetQueue().Single().VolumeWorkIds.Should().BeEquivalentTo(remoteWork.Works.Select(w => w.Id));
            seriesWorks.Works.Should().HaveCount(3);
        }

        [Test]
        public void should_have_no_volume_work_ids_without_series_works()
        {
            _trackedDownloads.Single().RemoteWork.SeriesWorks = null;

            Subject.Handle(new TrackedDownloadRefreshedEvent(_trackedDownloads));

            Subject.GetQueue().Single().VolumeWorkIds.Should().BeEmpty();
        }
    }
}
