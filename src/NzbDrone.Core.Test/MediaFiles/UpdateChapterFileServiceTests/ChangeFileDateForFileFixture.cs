using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.UpdateWorkFileServiceTests
{
    [TestFixture]
    public class ChangeFileDateForFileFixture : CoreTest<UpdateWorkFileService>
    {
        private readonly DateTime _veryOldReleaseDateUtc = new(1965, 01, 01, 0, 0, 0, 512, 512, DateTimeKind.Utc);
        private DateTime _lastWrite = new(2025, 07, 27, 12, 0, 0, 512, 512, DateTimeKind.Utc);
        private Series _series;
        private WorkFile _workFile;
        private string _seriesFolder;
        private List<Work> _chapters;

        [SetUp]
        public void Setup()
        {
            _seriesFolder = @"C:\Test\Series\Series Title".AsOsAgnostic();

            _series = Builder<Series>.CreateNew()
                                     .With(s => s.Path = _seriesFolder)
                                     .Build();

            _chapters = Builder<Work>.CreateListOfSize(1)
                                        .All()
                                        .With(e => e.ReleaseDateUtc = _lastWrite.AddDays(2))
                                        .Build()
                                        .ToList();

            _workFile = Builder<WorkFile>.CreateNew()
                                         .With(f => f.Path = Path.Combine(_series.Path, "Volume 1", "Series Title - S01E01.mkv").AsOsAgnostic())
                                         .With(f => f.RelativePath = @"Volume 1\Series Title - S01E01.mkv".AsOsAgnostic())
                                         .Build();

            Mocker.GetMock<IDiskProvider>()
                .Setup(x => x.FileGetLastWrite(_workFile.Path))
                .Returns(() => _lastWrite);

            Mocker.GetMock<IDiskProvider>()
                .Setup(x => x.FileSetLastWriteTime(_workFile.Path, It.IsAny<DateTime>()))
                .Callback<string, DateTime>((path, dateTime) =>
                {
                    _lastWrite = dateTime.Kind == DateTimeKind.Utc
                        ? dateTime
                        : dateTime.ToUniversalTime();
                });

            Mocker.GetMock<IConfigService>()
                .Setup(x => x.FileDate)
                .Returns(FileDateType.LocalReleaseDate);
        }

        [Test]
        public void should_change_date_once_only()
        {
            var previousWrite = new DateTime(_lastWrite.Ticks, _lastWrite.Kind);

            Subject.ChangeFileDateForFile(_workFile, _series, _chapters);
            Subject.ChangeFileDateForFile(_workFile, _series, _chapters);

            Mocker.GetMock<IDiskProvider>()
                .Verify(v => v.FileSetLastWriteTime(_workFile.Path, It.IsAny<DateTime>()), Times.Once());

            var actualWriteTime = Mocker.GetMock<IDiskProvider>().Object.FileGetLastWrite(_workFile.Path).ToLocalTime();
            actualWriteTime.Should().Be(_chapters[0].ReleaseDateUtc.Value.ToLocalTime().WithTicksFrom(previousWrite));
        }

        [Test]
        public void should_clamp_mtime_on_posix()
        {
            PosixOnly();

            var previousWrite = new DateTime(_lastWrite.Ticks, _lastWrite.Kind);
            _chapters[0].ReleaseDateUtc = _veryOldReleaseDateUtc;

            Subject.ChangeFileDateForFile(_workFile, _series, _chapters);
            Subject.ChangeFileDateForFile(_workFile, _series, _chapters);

            Mocker.GetMock<IDiskProvider>()
                .Verify(v => v.FileSetLastWriteTime(_workFile.Path, It.IsAny<DateTime>()), Times.Once());

            var actualWriteTime = Mocker.GetMock<IDiskProvider>().Object.FileGetLastWrite(_workFile.Path).ToLocalTime();
            actualWriteTime.Should().Be(DateTimeExtensions.EpochTime.ToLocalTime().WithTicksFrom(previousWrite));
        }

        [Test]
        public void should_not_clamp_mtime_on_windows()
        {
            WindowsOnly();

            var previousWrite = new DateTime(_lastWrite.Ticks, _lastWrite.Kind);
            _chapters[0].ReleaseDateUtc = _veryOldReleaseDateUtc;

            Subject.ChangeFileDateForFile(_workFile, _series, _chapters);
            Subject.ChangeFileDateForFile(_workFile, _series, _chapters);

            Mocker.GetMock<IDiskProvider>()
                .Verify(v => v.FileSetLastWriteTime(_workFile.Path, It.IsAny<DateTime>()), Times.Once());

            var actualWriteTime = Mocker.GetMock<IDiskProvider>().Object.FileGetLastWrite(_workFile.Path).ToLocalTime();
            actualWriteTime.Should().Be(_chapters[0].ReleaseDateUtc.Value.ToLocalTime().WithTicksFrom(previousWrite));
        }

        [Test]
        public void should_not_change_date_for_partial_release_date()
        {
            _chapters[0].ReleaseDate = "2025";
            _chapters[0].ReleaseDateUtc = new DateTime(2025, 12, 31, 0, 0, 0, DateTimeKind.Utc);

            Subject.ChangeFileDateForFile(_workFile, _series, _chapters);

            Mocker.GetMock<IDiskProvider>()
                .Verify(v => v.FileSetLastWriteTime(_workFile.Path, It.IsAny<DateTime>()), Times.Never());
        }
    }
}
