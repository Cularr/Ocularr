using System;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicReadCacheFixture : CoreTest<ComicReadCache>
    {
        private string _path;

        [SetUp]
        public void Setup()
        {
            _path = @"C:\Comics\Saga\Saga 001.cbz".AsOsAgnostic();

            Mocker.SetConstant<ICacheManager>(new CacheManager());

            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(_path)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetFileSize(_path)).Returns(100);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileGetLastWrite(_path)).Returns(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            GivenCreationTime(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        }

        private void GivenCreationTime(DateTime time)
        {
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileGetCreationTime(_path)).Returns(time);
        }

        [Test]
        public void should_return_cached_value_for_unchanged_file()
        {
            Subject.Set(_path, "pages", "cached");

            Subject.TryGet<string>(_path, "pages", out var value).Should().BeTrue();
            value.Should().Be("cached");
        }

        [Test]
        public void should_not_return_cached_value_for_replaced_file()
        {
            Subject.Set(_path, "pages", "cached");
            GivenCreationTime(new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc));

            Subject.TryGet<string>(_path, "pages", out _).Should().BeFalse();
        }
    }
}
