using System.Collections.Generic;
using System.IO;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport
{
    [TestFixture]
    public class GetSceneNameFixture : CoreTest
    {
        private readonly string _volumeName = "series.title.v02.scan.x264-scanlator";
        private readonly string _chapterName = "series.title.v02c23.scan.x264-scanlator";
        private LocalWork _localWork;

        [SetUp]
        public void Setup()
        {
            var series = Builder<Series>.CreateNew()
                                        .With(e => e.QualityProfile = new QualityProfile { Items = Qualities.QualityFixture.GetDefaultQualities() })
                                        .With(s => s.Path = @"C:\Test\Comic\Series Title".AsOsAgnostic())
                                        .Build();

            var chapter = Builder<Work>.CreateNew()
                                       .Build();

            _localWork = new LocalWork
            {
                Series = series,
                Works = new List<Work> { chapter },
                Path = Path.Combine(series.Path, "Series Title - V02C23 - Chapter Title.cbz"),
                Quality = new QualityModel(Quality.HybridMQ),
                ReleaseGroup = "DRONE"
            };
        }

        private void GivenExistingFileOnDisk()
        {
            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesWithRelativePath(It.IsAny<int>(), It.IsAny<string>()))
                  .Returns(new List<WorkFile>());
        }

        [Test]
        public void should_use_download_client_item_title_as_scene_name()
        {
            _localWork.DownloadClientChapterInfo = new ParsedWorkInfo
            {
                ReleaseTitle = _chapterName
            };

            SceneNameCalculator.GetSceneName(_localWork).Should()
                               .Be(_chapterName);
        }

        [Test]
        public void should_not_use_download_client_item_title_as_scene_name_if_full_volume()
        {
            _localWork.DownloadClientChapterInfo = new ParsedWorkInfo
            {
                ReleaseTitle = _volumeName,
                FullVolume = true
            };

            _localWork.Path = Path.Combine(@"C:\Test\Unsorted Comic", _volumeName, _chapterName)
                                     .AsOsAgnostic();

            SceneNameCalculator.GetSceneName(_localWork).Should()
                               .BeNull();
        }

        [Test]
        public void should_not_use_download_client_item_title_as_scene_name_if_there_are_other_media_files()
        {
            _localWork.OtherMediaFiles = true;
            _localWork.DownloadClientChapterInfo = new ParsedWorkInfo
            {
                ReleaseTitle = _volumeName,
                FullVolume = false
            };

            _localWork.Path = Path.Combine(@"C:\Test\Unsorted Comic", _volumeName, _chapterName)
                                     .AsOsAgnostic();

            SceneNameCalculator.GetSceneName(_localWork).Should()
                               .BeNull();
        }

        [Test]
        public void should_use_file_name_as_scenename_only_if_it_looks_like_scenename()
        {
            _localWork.Path = Path.Combine(@"C:\Test\Unsorted Comic", _volumeName, _chapterName + ".cbz")
                                     .AsOsAgnostic();

            SceneNameCalculator.GetSceneName(_localWork).Should()
                               .Be(_chapterName);
        }

        [Test]
        public void should_not_use_file_name_as_scenename_if_it_doesnt_look_like_scenename()
        {
            _localWork.Path = Path.Combine(@"C:\Test\Unsorted Comic", _chapterName, "aaaaa.cbz")
                                     .AsOsAgnostic();

            SceneNameCalculator.GetSceneName(_localWork).Should()
                               .BeNull();
        }

        [Test]
        public void should_use_folder_name_as_scenename_only_if_it_looks_like_scenename()
        {
            _localWork.FolderChapterInfo = new ParsedWorkInfo
            {
                ReleaseTitle = _chapterName
            };

            SceneNameCalculator.GetSceneName(_localWork).Should()
                               .Be(_chapterName);
        }

        [Test]
        public void should_not_use_folder_name_as_scenename_if_it_doesnt_look_like_scenename()
        {
            _localWork.Path = Path.Combine(@"C:\Test\Unsorted Comic", _chapterName, "aaaaa.cbz")
                                     .AsOsAgnostic();

            _localWork.FolderChapterInfo = new ParsedWorkInfo
            {
                ReleaseTitle = "aaaaa"
            };

            SceneNameCalculator.GetSceneName(_localWork).Should()
                               .BeNull();
        }

        [Test]
        public void should_not_use_folder_name_as_scenename_if_it_is_for_a_full_volume()
        {
            _localWork.Path = Path.Combine(@"C:\Test\Unsorted Comic", _chapterName, "aaaaa.epub")
                                     .AsOsAgnostic();

            _localWork.FolderChapterInfo = new ParsedWorkInfo
            {
                ReleaseTitle = _volumeName,
                FullVolume = true
            };

            SceneNameCalculator.GetSceneName(_localWork).Should()
                               .BeNull();
        }

        [Test]
        public void should_not_use_folder_name_as_scenename_if_it_is_for_batch()
        {
            var batchName = "[Scanlator] Series Title (V01-V62) [ScanHD] (Batch)";

            _localWork.DownloadClientChapterInfo = new ParsedWorkInfo
            {
                FullVolume = false,
                ReleaseTitle = batchName
            };

            _localWork.Path = Path.Combine(@"C:\Test\Unsorted Comic", batchName, "[Scanlator] Series Title - V01C14 [ScanHD].cbz")
                                     .AsOsAgnostic();

            _localWork.OtherMediaFiles = true;

            _localWork.FolderChapterInfo = new ParsedWorkInfo
            {
                ReleaseTitle = _volumeName,
                FullVolume = false
            };

            SceneNameCalculator.GetSceneName(_localWork).Should()
                               .BeNull();
        }

        [Test]
        public void should_not_use_folder_name_as_scenename_if_there_are_other_media_files()
        {
            _localWork.OtherMediaFiles = true;
            _localWork.Path = Path.Combine(@"C:\Test\Unsorted Comic", _chapterName, "aaaaa.cbz")
                                     .AsOsAgnostic();

            _localWork.FolderChapterInfo = new ParsedWorkInfo
            {
                ReleaseTitle = _volumeName,
                FullVolume = false
            };

            SceneNameCalculator.GetSceneName(_localWork).Should()
                               .BeNull();
        }

        [TestCase(".epub")]
        [TestCase(".cbr")]
        [TestCase(".par2")]
        [TestCase(".nzb")]
        public void should_remove_extension_from_nzb_title_for_scene_name(string extension)
        {
            _localWork.DownloadClientChapterInfo = new ParsedWorkInfo
            {
                ReleaseTitle = _chapterName + extension
            };

            SceneNameCalculator.GetSceneName(_localWork).Should()
                               .Be(_chapterName);
        }
    }
}
