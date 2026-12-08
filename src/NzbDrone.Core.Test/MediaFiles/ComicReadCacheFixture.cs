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
            _path = @"C:\Comics\Series Title\Series Title 001.cbz".AsOsAgnostic();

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
        public void should_not_return_cached_value_after_sidecar_was_added()
        {
            Subject.Set(_path, "metadata", "cached");

            var sidecar = @"C:\Comics\Series Title\Series Title 001.xml".AsOsAgnostic();
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(sidecar)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetFileSize(sidecar)).Returns(10);

            Subject.TryGet<string>(_path, "metadata", out _).Should().BeFalse();
        }

        [Test]
        public void should_not_return_cached_value_for_replaced_file()
        {
            Subject.Set(_path, "pages", "cached");
            GivenCreationTime(new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc));

            Subject.TryGet<string>(_path, "pages", out _).Should().BeFalse();
        }

        private string GivenFolder(params string[] pages)
        {
            var folder = @"C:\Comics\Series Title\Series Title 002".AsOsAgnostic();

            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(folder)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetFiles(folder, true)).Returns(pages);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderGetLastWrite(folder)).Returns(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));

            return folder;
        }

        [Test]
        public void should_return_cached_value_for_unchanged_folder()
        {
            var folder = GivenFolder("001.jpg", "ComicInfo.xml");
            Subject.Set(folder, "metadata", "cached");

            Subject.TryGet<string>(folder, "metadata", out var value).Should().BeTrue();
            value.Should().Be("cached");
        }

        [Test]
        public void should_not_return_cached_value_for_folder_with_removed_page()
        {
            var folder = GivenFolder("001.jpg", "002.jpg");
            Subject.Set(folder, "metadata", "cached");
            GivenFolder("001.jpg");

            Subject.TryGet<string>(folder, "metadata", out _).Should().BeFalse();
        }

        [Test]
        public void should_not_return_cached_value_for_folder_with_renamed_file()
        {
            var folder = GivenFolder("001.jpg", "ComicInfo.xml");
            Subject.Set(folder, "metadata", "cached");
            GivenFolder("001.jpg", "ComicInfo.xml.bak");

            Subject.TryGet<string>(folder, "metadata", out _).Should().BeFalse();
        }

        [Test]
        public void should_not_return_cached_value_for_folder_with_replaced_file()
        {
            var folder = GivenFolder("001.jpg", "ComicInfo.xml");
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetFileSize("ComicInfo.xml")).Returns(100);
            Subject.Set(folder, "metadata", "cached");
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetFileSize("ComicInfo.xml")).Returns(120);

            Subject.TryGet<string>(folder, "metadata", out _).Should().BeFalse();
        }
    }
}
