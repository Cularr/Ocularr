using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.History;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.Qualities;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.HistoryTests
{
    public class HistoryServiceFixture : CoreTest<HistoryService>
    {
        private QualityProfile _profile;
        private QualityProfile _profileCustom;

        [SetUp]
        public void Setup()
        {
            _profile = new QualityProfile
            {
                Cutoff = Quality.RetailMQ.Id,
                Items = QualityFixture.GetDefaultQualities(),
            };

            _profileCustom = new QualityProfile
            {
                Cutoff = Quality.RetailMQ.Id,
                Items = QualityFixture.GetDefaultQualities(Quality.RetailLQ),
            };
        }

        [Test]
        public void should_use_file_name_for_source_title_if_scene_name_is_null()
        {
            var series = Builder<Series>.CreateNew().Build();
            var chapters = Builder<Work>.CreateListOfSize(1).Build().ToList();
            var workFile = Builder<WorkFile>.CreateNew()
                                            .With(f => f.SceneName = null)
                                            .Build();

            var localWork = new LocalWork
            {
                Series = series,
                Works = chapters,
                Path = @"C:\Test\Unsorted\Series.v01c01.mkv"
            };

            var downloadClientItem = new DownloadClientItem
                                     {
                                         DownloadClientInfo = new DownloadClientItemClientInfo
                                         {
                                             Protocol = DownloadProtocol.Usenet,
                                             Id = 1,
                                             Name = "sab"
                                         },
                                         DownloadId = "abcd"
                                     };

            Subject.Handle(new ChapterImportedEvent(localWork, workFile, new List<DeletedWorkFile>(), true, downloadClientItem));

            Mocker.GetMock<IHistoryRepository>()
                .Verify(v => v.Insert(It.Is<WorkHistory>(h => h.SourceTitle == Path.GetFileNameWithoutExtension(localWork.Path))));
        }

        private List<WorkHistory> GivenRetagged(Dictionary<string, Tuple<string, string>> diff)
        {
            var series = Builder<Series>.CreateNew().With(s => s.Id = 3).With(s => s.Path = @"C:\Comics\Series".AsOsAgnostic()).Build();
            var works = Builder<Work>.CreateListOfSize(2).Build().ToList();
            var workFile = Builder<WorkFile>.CreateNew()
                                            .With(f => f.SeriesId = 3)
                                            .With(f => f.RelativePath = "Series v01.cbz")
                                            .With(f => f.ReleaseGroup = "Group")
                                            .With(f => f.Quality = new QualityModel(Quality.RetailMQ))
                                            .With(f => f.Languages = new List<Language> { Language.English })
                                            .With(f => f.Works = works)
                                            .Build();

            var inserted = new List<WorkHistory>();
            Mocker.GetMock<IHistoryRepository>()
                  .Setup(s => s.Insert(It.IsAny<WorkHistory>()))
                  .Callback<WorkHistory>(inserted.Add);

            Subject.Handle(new WorkFileRetaggedEvent(series, workFile, diff, true));

            return inserted;
        }

        [Test]
        public void should_record_rename_of_file_moved_from_other_series()
        {
            var series = new Series { Id = 2, Path = @"C:\Comics\Magazine".AsOsAgnostic() };
            var workFile = new WorkFile { Id = 5, SeriesId = 2, RelativePath = "Series c179.cbz", Quality = new QualityModel(Quality.RetailMQ), Languages = new List<Language>(), Works = new List<Work> { new Work { Id = 179 } } };
            var inserted = new List<WorkHistory>();

            Mocker.GetMock<IHistoryRepository>()
                  .Setup(s => s.Insert(It.IsAny<WorkHistory>()))
                  .Callback<WorkHistory>(h => inserted.Add(h));

            Subject.Handle(new WorkFileRenamedEvent(series, workFile, Path.Combine(@"C:\Comics\Series".AsOsAgnostic(), "Series c179.cbz"), "Series c179.cbz"));

            inserted.Should().ContainSingle();
            inserted.Single().Data["SourceRelativePath"].Should().Be("Series c179.cbz");
        }

        [Test]
        public void should_record_retag_for_every_work_of_the_file()
        {
            var inserted = GivenRetagged(new Dictionary<string, Tuple<string, string>> { { "Series", Tuple.Create("Old", "New") } });

            inserted.Should().HaveCount(2);
            inserted.Select(h => h.WorkId).Should().BeEquivalentTo(new[] { 1, 2 });
            inserted.Should().OnlyContain(h => h.EventType == WorkHistoryEventType.WorkFileRetagged &&
                                               h.SeriesId == 3 &&
                                               h.SourceTitle == Path.Combine(@"C:\Comics\Series".AsOsAgnostic(), "Series v01.cbz") &&
                                               h.Quality.Quality == Quality.RetailMQ &&
                                               h.Languages.Contains(Language.English) &&
                                               h.DownloadId == null);
        }

        [Test]
        public void should_record_retag_diff()
        {
            var inserted = GivenRetagged(new Dictionary<string, Tuple<string, string>> { { "Series", Tuple.Create("Old", "New") } });

            inserted[0].Data["TagsScrubbed"].Should().Be("True");
            inserted[0].Data["ReleaseGroup"].Should().Be("Group");
            var diff = STJson.Deserialize<List<Dictionary<string, string>>>(inserted[0].Data["Diff"]);

            diff.Should().ContainSingle();
            diff[0].Should().Equal(new Dictionary<string, string> { { "field", "Series" }, { "oldValue", "Old" }, { "newValue", "New" } });
        }

        [Test]
        public void should_leave_out_missing_old_value_of_retag_diff()
        {
            var inserted = GivenRetagged(new Dictionary<string, Tuple<string, string>> { { "Title", Tuple.Create<string, string>(null, "New") } });

            var diff = STJson.Deserialize<List<Dictionary<string, string>>>(inserted[0].Data["Diff"]);

            diff[0].Should().Equal(new Dictionary<string, string> { { "field", "Title" }, { "newValue", "New" } });
        }

        [Test]
        public void should_record_retag_without_changed_fields()
        {
            var inserted = GivenRetagged(new Dictionary<string, Tuple<string, string>>());

            inserted.Should().HaveCount(2);
            STJson.Deserialize<List<Dictionary<string, string>>>(inserted[0].Data["Diff"]).Should().BeEmpty();
        }
    }
}
