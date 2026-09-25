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
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport
{
    [TestFixture]
    public class GetSceneNameFixture : CoreTest
    {
        private LocalChapter _localChapter;
        private string _volumeName = "series.title.s02.dvdrip.x264-ingot";
        private string _chapterName = "series.title.s02e23.dvdrip.x264-ingot";

        [SetUp]
        public void Setup()
        {
            var series = Builder<Series>.CreateNew()
                                        .With(e => e.QualityProfile = new QualityProfile { Items = Qualities.QualityFixture.GetDefaultQualities() })
                                        .With(s => s.Path = @"C:\Test\TV\Series Title".AsOsAgnostic())
                                        .Build();

            var chapter = Builder<Chapter>.CreateNew()
                                          .Build();

            _localChapter = new LocalChapter
                            {
                                Series = series,
                                Chapters = new List<Chapter> { chapter },
                                Path = Path.Combine(series.Path, "Series Title - S02E23 - Chapter Title.mkv"),
                                Quality = new QualityModel(Quality.Bluray720p),
                                ReleaseGroup = "DRONE"
                            };
        }

        private void GivenExistingFileOnDisk()
        {
            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesWithRelativePath(It.IsAny<int>(), It.IsAny<string>()))
                  .Returns(new List<ChapterFile>());
        }

        [Test]
        public void should_use_download_client_item_title_as_scene_name()
        {
            _localChapter.DownloadClientChapterInfo = new ParsedChapterInfo
                                                      {
                                                          ReleaseTitle = _chapterName
                                                      };

            SceneNameCalculator.GetSceneName(_localChapter).Should()
                               .Be(_chapterName);
        }

        [Test]
        public void should_not_use_download_client_item_title_as_scene_name_if_full_volume()
        {
            _localChapter.DownloadClientChapterInfo = new ParsedChapterInfo
                                                      {
                                                          ReleaseTitle = _volumeName,
                                                          FullVolume = true
                                                      };

            _localChapter.Path = Path.Combine(@"C:\Test\Unsorted TV", _volumeName, _chapterName)
                                     .AsOsAgnostic();

            SceneNameCalculator.GetSceneName(_localChapter).Should()
                               .BeNull();
        }

        [Test]
        public void should_not_use_download_client_item_title_as_scene_name_if_there_are_other_video_files()
        {
            _localChapter.OtherVideoFiles = true;
            _localChapter.DownloadClientChapterInfo = new ParsedChapterInfo
                                                      {
                                                          ReleaseTitle = _volumeName,
                                                          FullVolume = false
                                                      };

            _localChapter.Path = Path.Combine(@"C:\Test\Unsorted TV", _volumeName, _chapterName)
                                     .AsOsAgnostic();

            SceneNameCalculator.GetSceneName(_localChapter).Should()
                               .BeNull();
        }

        [Test]
        public void should_use_file_name_as_scenename_only_if_it_looks_like_scenename()
        {
            _localChapter.Path = Path.Combine(@"C:\Test\Unsorted TV", _volumeName, _chapterName + ".mkv")
                                     .AsOsAgnostic();

            SceneNameCalculator.GetSceneName(_localChapter).Should()
                               .Be(_chapterName);
        }

        [Test]
        public void should_not_use_file_name_as_scenename_if_it_doesnt_look_like_scenename()
        {
            _localChapter.Path = Path.Combine(@"C:\Test\Unsorted TV", _chapterName, "aaaaa.mkv")
                                     .AsOsAgnostic();

            SceneNameCalculator.GetSceneName(_localChapter).Should()
                               .BeNull();
        }

        [Test]
        public void should_use_folder_name_as_scenename_only_if_it_looks_like_scenename()
        {
            _localChapter.FolderChapterInfo = new ParsedChapterInfo
                                              {
                                                  ReleaseTitle = _chapterName
                                              };

            SceneNameCalculator.GetSceneName(_localChapter).Should()
                               .Be(_chapterName);
        }

        [Test]
        public void should_not_use_folder_name_as_scenename_if_it_doesnt_look_like_scenename()
        {
            _localChapter.Path = Path.Combine(@"C:\Test\Unsorted TV", _chapterName, "aaaaa.mkv")
                                     .AsOsAgnostic();

            _localChapter.FolderChapterInfo = new ParsedChapterInfo
                                              {
                                                  ReleaseTitle = "aaaaa"
                                              };

            SceneNameCalculator.GetSceneName(_localChapter).Should()
                               .BeNull();
        }

        [Test]
        public void should_not_use_folder_name_as_scenename_if_it_is_for_a_full_volume()
        {
            _localChapter.Path = Path.Combine(@"C:\Test\Unsorted TV", _chapterName, "aaaaa.mkv")
                                     .AsOsAgnostic();

            _localChapter.FolderChapterInfo = new ParsedChapterInfo
                                              {
                                                  ReleaseTitle = _volumeName,
                                                  FullVolume = true
                                              };

            SceneNameCalculator.GetSceneName(_localChapter).Should()
                               .BeNull();
        }

        [Test]
        public void should_not_use_folder_name_as_scenename_if_it_is_for_batch()
        {
            var batchName = "[HorribleSubs] Series Title (01-62) [1080p] (Batch)";

            _localChapter.DownloadClientChapterInfo = new ParsedChapterInfo
                                                      {
                                                          FullVolume = false,
                                                          ReleaseTitle = batchName
                                                      };

            _localChapter.Path = Path.Combine(@"C:\Test\Unsorted TV", batchName, "[HorribleSubs] Series Title - 14 [1080p].mkv")
                                     .AsOsAgnostic();

            _localChapter.OtherVideoFiles = true;

            _localChapter.FolderChapterInfo = new ParsedChapterInfo
                                              {
                                                  ReleaseTitle = _volumeName,
                                                  FullVolume = false
                                              };

            SceneNameCalculator.GetSceneName(_localChapter).Should()
                               .BeNull();
        }

        [Test]
        public void should_not_use_folder_name_as_scenename_if_there_are_other_video_files()
        {
            _localChapter.OtherVideoFiles = true;
            _localChapter.Path = Path.Combine(@"C:\Test\Unsorted TV", _chapterName, "aaaaa.mkv")
                                     .AsOsAgnostic();

            _localChapter.FolderChapterInfo = new ParsedChapterInfo
                                              {
                                                  ReleaseTitle = _volumeName,
                                                  FullVolume = false
                                              };

            SceneNameCalculator.GetSceneName(_localChapter).Should()
                               .BeNull();
        }

        [TestCase(".mkv")]
        [TestCase(".par2")]
        [TestCase(".nzb")]
        public void should_remove_extension_from_nzb_title_for_scene_name(string extension)
        {
            _localChapter.DownloadClientChapterInfo = new ParsedChapterInfo
                                                      {
                                                          ReleaseTitle = _chapterName + extension
                                                      };

            SceneNameCalculator.GetSceneName(_localChapter).Should()
                               .Be(_chapterName);
        }
    }
}
