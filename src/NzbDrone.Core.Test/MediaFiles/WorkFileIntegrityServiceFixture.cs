using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class WorkFileIntegrityServiceFixture : CoreTest<WorkFileIntegrityService>
    {
        private Series _series;
        private WorkFile _intact;
        private WorkFile _damaged;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 1, Title = "Series", Path = "/library/Series".AsOsAgnostic() };
            _intact = new WorkFile { Id = 1, SeriesId = 1, RelativePath = "Series v01.cbz" };
            _damaged = new WorkFile { Id = 2, SeriesId = 1, RelativePath = "Series v02.cbz" };

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetAllSeries())
                  .Returns(new List<Series> { _series });

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetAllSeriesPaths())
                  .Returns(new Dictionary<int, string> { { 1, _series.Path } });

            Mocker.GetMock<IMediaFileRepository>()
                  .Setup(s => s.GetFilesBySeries(1))
                  .Returns(() => new List<WorkFile> { _intact, _damaged });

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(It.IsAny<string>()))
                  .Returns(true);

            Mocker.GetMock<IComicArchiveService>()
                  .Setup(s => s.IsIntact(It.IsAny<string>()))
                  .Returns(true);

            GivenDamaged(_damaged);
        }

        private string GetPath(WorkFile workFile)
        {
            return Path.Combine(_series.Path, workFile.RelativePath);
        }

        private void GivenDamaged(WorkFile workFile, bool damaged = true)
        {
            Mocker.GetMock<IComicArchiveService>()
                  .Setup(s => s.IsIntact(GetPath(workFile)))
                  .Returns(!damaged);
        }

        private void VerifyStored(params WorkFile[] files)
        {
            Mocker.GetMock<IMediaFileRepository>()
                  .Verify(v => v.SetFields(It.Is<IList<WorkFile>>(l => l.Select(f => f.Id).SequenceEqual(files.Select(f => f.Id))), It.IsAny<Expression<Func<WorkFile, object>>[]>()), Times.Once());
        }

        [Test]
        public void should_require_disk_access()
        {
            new CheckWorkFileIntegrityCommand().RequiresDiskAccess.Should().BeTrue();
        }

        [Test]
        public void should_store_newly_damaged_files()
        {
            Subject.Execute(new CheckWorkFileIntegrityCommand());

            _damaged.IsDamaged.Should().BeTrue();
            _intact.IsDamaged.Should().BeFalse();
            VerifyStored(_damaged);
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_clear_files_fixed_since_last_check()
        {
            _damaged.IsDamaged = true;
            GivenDamaged(_damaged, false);

            Subject.Execute(new CheckWorkFileIntegrityCommand());

            _damaged.IsDamaged.Should().BeFalse();
            VerifyStored(_damaged);
        }

        [Test]
        public void should_not_write_unchanged_files()
        {
            _damaged.IsDamaged = true;

            Subject.Execute(new CheckWorkFileIntegrityCommand());

            Mocker.GetMock<IMediaFileRepository>()
                  .Verify(v => v.SetFields(It.IsAny<IList<WorkFile>>(), It.IsAny<Expression<Func<WorkFile, object>>[]>()), Times.Never());
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_publish_event_when_finished()
        {
            Subject.Execute(new CheckWorkFileIntegrityCommand());

            Mocker.GetMock<NzbDrone.Core.Messaging.Events.IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.IsAny<WorkFileIntegrityCheckedEvent>()), Times.Once());
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_keep_state_of_missing_files()
        {
            _damaged.IsDamaged = true;

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(GetPath(_damaged)))
                  .Returns(false);

            Subject.Execute(new CheckWorkFileIntegrityCommand());

            _damaged.IsDamaged.Should().BeTrue();
            Mocker.GetMock<IComicArchiveService>().Verify(v => v.IsIntact(GetPath(_damaged)), Times.Never());
        }

        [Test]
        public void should_keep_checking_when_a_file_disappears_or_is_not_readable()
        {
            var removed = new WorkFile { Id = 3, SeriesId = 1, RelativePath = "Series v03.cbz" };
            var locked = new WorkFile { Id = 4, SeriesId = 1, RelativePath = "Series v04.cbz" };

            Mocker.GetMock<IMediaFileRepository>()
                  .Setup(s => s.GetFilesBySeries(1))
                  .Returns(new List<WorkFile> { removed, locked, _damaged });

            Mocker.GetMock<IComicArchiveService>()
                  .Setup(s => s.IsIntact(GetPath(removed)))
                  .Throws(new FileNotFoundException());

            Mocker.GetMock<IComicArchiveService>()
                  .Setup(s => s.IsIntact(GetPath(locked)))
                  .Throws(new UnauthorizedAccessException());

            Subject.Execute(new CheckWorkFileIntegrityCommand());

            VerifyStored(_damaged);
            ExceptionVerification.ExpectedWarns(2);
        }

        [Test]
        public void should_list_damaged_files_with_full_path()
        {
            Mocker.GetMock<IMediaFileRepository>()
                  .Setup(s => s.GetDamagedFiles())
                  .Returns(new List<WorkFile> { _damaged });

            Subject.GetDamagedFiles().Should().Equal(GetPath(_damaged));
        }
    }
}
