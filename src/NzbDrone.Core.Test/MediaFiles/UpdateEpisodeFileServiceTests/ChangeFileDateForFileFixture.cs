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
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.UpdateChapterFileServiceTests
{
    [TestFixture]
    public class ChangeFileDateForFileFixture : CoreTest<UpdateChapterFileService>
    {
        private readonly DateTime _veryOldReleaseDateUtc = new(1965, 01, 01, 0, 0, 0, 512, 512, DateTimeKind.Utc);
        private DateTime _lastWrite = new(2025, 07, 27, 12, 0, 0, 512, 512, DateTimeKind.Utc);
        private Series _series;
        private ChapterFile _chapterFile;
        private string _seriesFolder;
        private List<Chapter> _chapters;

        [SetUp]
        public void Setup()
        {
            _seriesFolder = @"C:\Test\Series\Series Title".AsOsAgnostic();

            _series = Builder<Series>.CreateNew()
                                     .With(s => s.Path = _seriesFolder)
                                     .Build();

            _chapters = Builder<Chapter>.CreateListOfSize(1)
                                        .All()
                                        .With(e => e.ReleaseDateUtc = _lastWrite.AddDays(2))
                                        .Build()
                                        .ToList();

            _chapterFile = Builder<ChapterFile>.CreateNew()
                                               .With(f => f.Path = Path.Combine(_series.Path, "Volume 1", "Series Title - S01E01.mkv").AsOsAgnostic())
                                               .With(f => f.RelativePath = @"Volume 1\Series Title - S01E01.mkv".AsOsAgnostic())
                                               .Build();

            Mocker.GetMock<IDiskProvider>()
                .Setup(x => x.FileGetLastWrite(_chapterFile.Path))
                .Returns(() => _lastWrite);

            Mocker.GetMock<IDiskProvider>()
                .Setup(x => x.FileSetLastWriteTime(_chapterFile.Path, It.IsAny<DateTime>()))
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

            Subject.ChangeFileDateForFile(_chapterFile, _series, _chapters);
            Subject.ChangeFileDateForFile(_chapterFile, _series, _chapters);

            Mocker.GetMock<IDiskProvider>()
                .Verify(v => v.FileSetLastWriteTime(_chapterFile.Path, It.IsAny<DateTime>()), Times.Once());

            var actualWriteTime = Mocker.GetMock<IDiskProvider>().Object.FileGetLastWrite(_chapterFile.Path).ToLocalTime();
            actualWriteTime.Should().Be(_chapters[0].ReleaseDateUtc.Value.ToLocalTime().WithTicksFrom(previousWrite));
        }

        [Test]
        public void should_clamp_mtime_on_posix()
        {
            PosixOnly();

            var previousWrite = new DateTime(_lastWrite.Ticks, _lastWrite.Kind);
            _chapters[0].ReleaseDateUtc = _veryOldReleaseDateUtc;

            Subject.ChangeFileDateForFile(_chapterFile, _series, _chapters);
            Subject.ChangeFileDateForFile(_chapterFile, _series, _chapters);

            Mocker.GetMock<IDiskProvider>()
                .Verify(v => v.FileSetLastWriteTime(_chapterFile.Path, It.IsAny<DateTime>()), Times.Once());

            var actualWriteTime = Mocker.GetMock<IDiskProvider>().Object.FileGetLastWrite(_chapterFile.Path).ToLocalTime();
            actualWriteTime.Should().Be(DateTimeExtensions.EpochTime.ToLocalTime().WithTicksFrom(previousWrite));
        }

        [Test]
        public void should_not_clamp_mtime_on_windows()
        {
            WindowsOnly();

            var previousWrite = new DateTime(_lastWrite.Ticks, _lastWrite.Kind);
            _chapters[0].ReleaseDateUtc = _veryOldReleaseDateUtc;

            Subject.ChangeFileDateForFile(_chapterFile, _series, _chapters);
            Subject.ChangeFileDateForFile(_chapterFile, _series, _chapters);

            Mocker.GetMock<IDiskProvider>()
                .Verify(v => v.FileSetLastWriteTime(_chapterFile.Path, It.IsAny<DateTime>()), Times.Once());

            var actualWriteTime = Mocker.GetMock<IDiskProvider>().Object.FileGetLastWrite(_chapterFile.Path).ToLocalTime();
            actualWriteTime.Should().Be(_chapters[0].ReleaseDateUtc.Value.ToLocalTime().WithTicksFrom(previousWrite));
        }
    }
}
