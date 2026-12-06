using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using FluentValidation;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.AutoTagging;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Commands;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Validation.Paths;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.ComicTests.SeriesServiceTests
{
    [TestFixture]
    public class UpdateMultipleSeriesFixture : CoreTest<SeriesService>
    {
        private List<Series> _series;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateListOfSize(5)
                .All()
                .With(s => s.QualityProfileId = 1)
                .With(s => s.Monitored)
                .With(s => s.VolumeFolder)
                .With(s => s.Path = @"C:\Test\name".AsOsAgnostic())
                .With(s => s.RootFolderPath = "")
                .With(s => s.PendingPath = null)
                .Build().ToList();

            Mocker.GetMock<IAutoTaggingService>()
                .Setup(s => s.GetTagChanges(It.IsAny<Series>()))
                .Returns(new AutoTaggingChanges());

            Mocker.GetMock<IManageCommandQueue>()
                .Setup(s => s.All())
                .Returns(new List<CommandModel>());

            GivenSavedPaths(new Dictionary<int, string>());

            Mocker.SetConstant<ISeriesPathClashService>(Mocker.Resolve<SeriesPathClashService>());
        }

        private void GivenPendingMove(IEnumerable<int> seriesIds)
        {
            Mocker.GetMock<IManageCommandQueue>()
                .Setup(s => s.All())
                .Returns(new List<CommandModel>
                {
                    new CommandModel
                    {
                        Status = CommandStatus.Queued,
                        Body = new BulkMoveSeriesCommand
                        {
                            Series = seriesIds.Select(id => new BulkMoveSeries { SeriesId = id }).ToList()
                        }
                    }
                });
        }

        [Test]
        public void should_call_repo_updateMany()
        {
            Subject.UpdateSeries(_series, true);

            Mocker.GetMock<ISeriesRepository>().Verify(v => v.UpdateMany(_series), Times.Once());
        }

        [Test]
        public void should_update_path_when_rootFolderPath_is_supplied()
        {
            var newRoot = @"C:\Test\Series2".AsOsAgnostic();
            _series.ForEach(s => s.RootFolderPath = newRoot);

            Mocker.GetMock<IBuildSeriesPaths>()
                  .Setup(s => s.BuildPath(It.IsAny<Series>(), true))
                  .Returns<Series, bool>((s, u) => Path.Combine(s.RootFolderPath, s.Title));

            Subject.UpdateSeries(_series, false).ForEach(s => s.Path.Should().StartWith(newRoot));
        }

        [Test]
        public void should_not_update_path_directly_when_deferring()
        {
            var newRoot = @"C:\Test\TV2".AsOsAgnostic();
            _series.ForEach(s => s.RootFolderPath = newRoot);

            Mocker.GetMock<IBuildSeriesPaths>()
                  .Setup(s => s.BuildPath(It.IsAny<Series>(), false))
                  .Returns<Series, bool>((s, u) => Path.Combine(s.RootFolderPath, s.Title));

            var originalPaths = _series.ToDictionary(s => s.Id, s => s.Path);

            var result = Subject.UpdateSeries(_series, true);

            result.Should().OnlyContain(s => s.Path == originalPaths[s.Id]);
        }

        [Test]
        public void should_not_update_path_when_deferred_and_rootFolderPath_is_empty()
        {
            var result = Subject.UpdateSeries(_series, true);

            result.ForEach(s =>
            {
                var expectedPath = _series.Single(ser => ser.Id == s.Id).Path;
                s.Path.Should().Be(expectedPath);
            });

            Mocker.GetMock<IBuildSeriesPaths>().Verify(v => v.BuildPath(It.IsAny<Series>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_be_able_to_update_many_series()
        {
            var series = Builder<Series>.CreateListOfSize(50)
                                        .All()
                                        .With(s => s.Path = (@"C:\Test\Series\" + s.Path).AsOsAgnostic())
                                        .Build()
                                        .ToList();

            var newRoot = @"C:\Test\Series2".AsOsAgnostic();
            series.ForEach(s => s.RootFolderPath = newRoot);

            Mocker.GetMock<IBuildSeriesPaths>()
                  .Setup(s => s.BuildPath(It.IsAny<Series>(), true))
                  .Returns<Series, bool>((s, u) => Path.Combine(s.RootFolderPath, s.Title));

            Subject.UpdateSeries(series, false);
        }

        [Test]
        public void should_add_and_remove_tags()
        {
            _series[0].Tags = new HashSet<int> { 1, 2 };

            Mocker.GetMock<IAutoTaggingService>()
                .Setup(s => s.GetTagChanges(_series[0]))
                .Returns(new AutoTaggingChanges
                {
                    TagsToAdd = new HashSet<int> { 3 },
                    TagsToRemove = new HashSet<int> { 1 }
                });

            var result = Subject.UpdateSeries(_series, false);

            result[0].Tags.Should().BeEquivalentTo(new[] { 2, 3 });
        }

        [Test]
        public void should_not_overwrite_pending_path_when_a_move_is_already_pending()
        {
            var newRoot = @"C:\Test\TV2".AsOsAgnostic();
            var existingPendingPath = @"C:\Test\TV3\name".AsOsAgnostic();

            _series.ForEach(s =>
            {
                s.RootFolderPath = newRoot;
                s.PendingPath = existingPendingPath;
            });

            GivenPendingMove(_series.Select(s => s.Id));

            var result = Subject.UpdateSeries(_series, true);

            ExceptionVerification.ExpectedWarns(_series.Count);

            result.Should().OnlyContain(s => s.PendingPath == existingPendingPath);
            Mocker.GetMock<IBuildSeriesPaths>().Verify(v => v.BuildPath(It.IsAny<Series>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_set_pending_path_when_deferring()
        {
            var newRoot = @"C:\Test\TV2".AsOsAgnostic();
            _series.ForEach(s => s.RootFolderPath = newRoot);

            Mocker.GetMock<IBuildSeriesPaths>()
                  .Setup(s => s.BuildPath(It.IsAny<Series>(), false))
                  .Returns<Series, bool>((s, u) => Path.Combine(s.RootFolderPath, s.Title));

            var result = Subject.UpdateSeries(_series, true);

            result.Should().OnlyContain(s => s.PendingPath != null && s.PendingPath.StartsWith(newRoot));
        }

        [Test]
        public void should_push_bulk_move_command_when_deferring()
        {
            var newRoot = @"C:\Test\TV2".AsOsAgnostic();
            _series.ForEach(s => s.RootFolderPath = newRoot);

            Mocker.GetMock<IBuildSeriesPaths>()
                  .Setup(s => s.BuildPath(It.IsAny<Series>(), false))
                  .Returns<Series, bool>((s, u) => Path.Combine(s.RootFolderPath, s.Title));

            Subject.UpdateSeries(_series, true);

            Mocker.GetMock<IManageCommandQueue>()
                .Verify(v => v.Push(It.Is<BulkMoveSeriesCommand>(c => c.Series.Select(m => m.SeriesId).ToList().SequenceEqual(_series.Select(s => s.Id).ToList())), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()), Times.Once());
        }

        [Test]
        public void should_not_push_bulk_move_command_when_a_move_is_already_pending()
        {
            var newRoot = @"C:\Test\TV2".AsOsAgnostic();
            _series.ForEach(s =>
            {
                s.RootFolderPath = newRoot;
                s.PendingPath = @"C:\Test\TV3\name".AsOsAgnostic();
            });

            GivenPendingMove(_series.Select(s => s.Id));

            Subject.UpdateSeries(_series, true);

            ExceptionVerification.ExpectedWarns(_series.Count);

            Mocker.GetMock<IManageCommandQueue>()
                .Verify(v => v.Push(It.IsAny<BulkMoveSeriesCommand>(), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()), Times.Never());
        }

        [Test]
        public void should_not_push_bulk_move_command_when_not_deferring()
        {
            var newRoot = @"C:\Test\TV2".AsOsAgnostic();
            _series.ForEach(s => s.RootFolderPath = newRoot);

            Mocker.GetMock<IBuildSeriesPaths>()
                  .Setup(s => s.BuildPath(It.IsAny<Series>(), true))
                  .Returns<Series, bool>((s, u) => Path.Combine(s.RootFolderPath, s.Title));

            Subject.UpdateSeries(_series, false);

            Mocker.GetMock<IManageCommandQueue>()
                .Verify(v => v.Push(It.IsAny<BulkMoveSeriesCommand>(), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()), Times.Never());
        }

        [Test]
        public void should_not_touch_path_or_pending_path_for_series_with_genuine_pending_move_when_not_moving_files()
        {
            var pendingPath = @"C:\Test\TV3\name".AsOsAgnostic();
            _series.ForEach(s => s.PendingPath = pendingPath);
            GivenPendingMove(_series.Select(s => s.Id));

            var originalPaths = _series.ToDictionary(s => s.Id, s => s.Path);

            _series[0].Tags = new HashSet<int> { 1 };
            Mocker.GetMock<IAutoTaggingService>()
                .Setup(s => s.GetTagChanges(_series[0]))
                .Returns(new AutoTaggingChanges { TagsToAdd = new HashSet<int> { 2 } });

            var result = Subject.UpdateSeries(_series, false);

            result.Should().OnlyContain(s => s.Path == originalPaths[s.Id] && s.PendingPath == pendingPath);
            result[0].Tags.Should().Contain(2);
        }

        private List<Series> GivenSeriesRows()
        {
            var series = new List<Series>
            {
                new Series { Id = 1, Title = "Series Title", Year = 1940, Path = @"C:\Comics\Series Title".AsOsAgnostic() },
                new Series { Id = 2, Title = "Series Title", Year = 2016, Path = @"C:\Other\Series Title (2016)".AsOsAgnostic() }
            };

            Mocker.GetMock<IBuildSeriesPaths>()
                  .Setup(s => s.BuildPath(It.IsAny<Series>(), It.IsAny<bool>()))
                  .Returns<Series, bool>((s, u) => Path.Combine(s.RootFolderPath, s.Title));

            return series;
        }

        private void GivenSavedPaths(Dictionary<int, string> paths)
        {
            Mocker.GetMock<ISeriesRepository>()
                  .Setup(s => s.AllSeriesPaths())
                  .Returns(paths);
        }

        [Test]
        public void should_refuse_two_series_moving_to_same_path()
        {
            var series = GivenSeriesRows();
            var newRoot = @"C:\New".AsOsAgnostic();
            series.ForEach(s => s.RootFolderPath = newRoot);
            GivenSavedPaths(series.ToDictionary(s => s.Id, s => s.Path));

            Assert.Throws<ValidationException>(() => Subject.UpdateSeries(series, true))
                  .Message.Should().Contain($"Path '{Path.Combine(newRoot, "Series Title")}' is already configured for another series");

            Mocker.GetMock<ISeriesRepository>().Verify(v => v.UpdateMany(It.IsAny<List<Series>>()), Times.Never());
            Mocker.GetMock<IManageCommandQueue>().Verify(v => v.Push(It.IsAny<BulkMoveSeriesCommand>(), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()), Times.Never());
        }

        [TestCase(true)]
        [TestCase(false)]
        public void should_refuse_path_of_saved_series_outside_request(bool moveFiles)
        {
            var series = GivenSeriesRows();
            var newRoot = @"C:\Comics".AsOsAgnostic();
            series[1].RootFolderPath = newRoot;
            GivenSavedPaths(series.ToDictionary(s => s.Id, s => s.Path));

            Assert.Throws<ValidationException>(() => Subject.UpdateSeries(new List<Series> { series[1] }, moveFiles));

            Mocker.GetMock<ISeriesRepository>().Verify(v => v.UpdateMany(It.IsAny<List<Series>>()), Times.Never());
        }

        [Test]
        public void should_refuse_path_still_used_by_other_selected_series()
        {
            var series = GivenSeriesRows();
            var newRoot = @"C:\New".AsOsAgnostic();
            series[1].Title = "Other Series";
            series[1].Path = Path.Combine(newRoot, "Series Title");
            series.ForEach(s => s.RootFolderPath = newRoot);
            GivenSavedPaths(series.ToDictionary(s => s.Id, s => s.Path));

            Assert.Throws<ValidationException>(() => Subject.UpdateSeries(series, true));
        }

        [Test]
        public void should_refuse_path_reserved_by_pending_move()
        {
            var series = GivenSeriesRows();
            var newRoot = @"C:\New".AsOsAgnostic();
            var moving = new Series { Id = 1, Title = "Series Title", Path = series[0].Path, PendingPath = Path.Combine(newRoot, "Series Title") };
            series[1].RootFolderPath = newRoot;
            GivenSavedPaths(series.ToDictionary(s => s.Id, s => s.Path));
            GivenPendingMove(new[] { 1 });
            Mocker.GetMock<ISeriesRepository>().Setup(s => s.Get(It.IsAny<IEnumerable<int>>())).Returns(new List<Series> { moving });

            Assert.Throws<ValidationException>(() => Subject.UpdateSeries(new List<Series> { series[1] }, true));
        }

        [Test]
        public void should_not_check_series_without_root_folder_change()
        {
            var series = GivenSeriesRows();
            series[1].Path = series[0].Path;
            series[1].RootFolderPath = "";
            GivenSavedPaths(series.ToDictionary(s => s.Id, s => s.Path));

            Subject.UpdateSeries(new List<Series> { series[1] }, false);

            Mocker.GetMock<ISeriesRepository>().Verify(v => v.UpdateMany(It.IsAny<List<Series>>()), Times.Once());
        }
    }
}
