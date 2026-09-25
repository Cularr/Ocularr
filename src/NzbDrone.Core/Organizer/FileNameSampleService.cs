using System.Collections.Generic;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.Organizer
{
    public interface IFilenameSampleService
    {
        SampleResult GetStandardSample(NamingConfig nameSpec);
        SampleResult GetMultiChapterSample(NamingConfig nameSpec);
        SampleResult GetDailySample(NamingConfig nameSpec);
        SampleResult GetAnimeSample(NamingConfig nameSpec);
        SampleResult GetAnimeMultiChapterSample(NamingConfig nameSpec);
        string GetSeriesFolderSample(NamingConfig nameSpec);
        string GetVolumeFolderSample(NamingConfig nameSpec);
        string GetSpecialsFolderSample(NamingConfig nameSpec);
    }

    public class FileNameSampleService : IFilenameSampleService
    {
        private readonly IBuildFileNames _buildFileNames;
        private static Series _standardSeries;
        private static Series _dailySeries;
        private static Series _animeSeries;
        private static Chapter _chapter1;
        private static Chapter _chapter2;
        private static Chapter _chapter3;
        private static List<Chapter> _singleChapter;
        private static List<Chapter> _multiChapters;
        private static ChapterFile _singleChapterFile;
        private static ChapterFile _multiChapterFile;
        private static ChapterFile _dailyChapterFile;
        private static ChapterFile _animeChapterFile;
        private static ChapterFile _animeMultiChapterFile;
        private static List<CustomFormat> _customFormats;

        public FileNameSampleService(IBuildFileNames buildFileNames)
        {
            _buildFileNames = buildFileNames;

            _standardSeries = new Series
            {
                Ordering = Order.Hierarchical,
                Title = "The Series Title's!",
                Year = 2010,
                BakaId = 12345
            };

            _dailySeries = new Series
            {
                Ordering = Order.Chronological,
                Title = "The Series Title's!",
                Year = 2010,
                BakaId = 12345
            };

            _animeSeries = new Series
            {
                Ordering = Order.Sequential,
                Title = "The Series Title's!",
                Year = 2010,
                BakaId = 12345
            };

            _chapter1 = new Chapter
            {
                VolumeNumber = 1,
                ChapterNumber = 1,
                Title = "Chapter Title (1)",
                ReleaseDate = "2013-10-30",
                AbsoluteChapterNumber = 1,
            };

            _chapter2 = new Chapter
            {
                VolumeNumber = 1,
                ChapterNumber = 2,
                Title = "Chapter Title (2)",
                AbsoluteChapterNumber = 2
            };

            _chapter3 = new Chapter
            {
                VolumeNumber = 1,
                ChapterNumber = 3,
                Title = "Chapter Title (3)",
                AbsoluteChapterNumber = 3
            };

            _singleChapter = new List<Chapter> { _chapter1 };
            _multiChapters = new List<Chapter> { _chapter1, _chapter2, _chapter3 };

            var mediaInfo = new MediaInfoModel
            {
                VideoFormat = "AVC",
                VideoBitDepth = 10,
                VideoColourPrimaries = "bt2020",
                VideoTransferCharacteristics = "HLG",
                AudioStreams =
                [
                    new MediaInfoAudioStreamModel
                    {
                        Language = "ger",
                        Format = "dts",
                        Channels = 6,
                        ChannelPositions = "5.1",
                    }
                ],
                SubtitleStreams =
                [
                    new MediaInfoSubtitleStreamModel { Language = "eng" },
                    new MediaInfoSubtitleStreamModel { Language = "ger" }
                ],
            };

            var mediaInfoAnime = new MediaInfoModel
            {
                VideoFormat = "AVC",
                VideoBitDepth = 10,
                VideoColourPrimaries = "BT.2020",
                VideoTransferCharacteristics = "HLG",
                AudioStreams =
                [
                    new MediaInfoAudioStreamModel
                    {
                        Language = "jpn",
                        Format = "dts",
                        Channels = 6,
                        ChannelPositions = "5.1",
                    }
                ],
                SubtitleStreams =
                [
                    new MediaInfoSubtitleStreamModel { Language = "jpn" },
                    new MediaInfoSubtitleStreamModel { Language = "eng" }
                ],
            };

            _customFormats = new List<CustomFormat>
            {
                new CustomFormat
                {
                    Name = "Surround Sound",
                    IncludeCustomFormatWhenRenaming = true
                },
                new CustomFormat
                {
                    Name = "x264",
                    IncludeCustomFormatWhenRenaming = true
                }
            };

            _singleChapterFile = new ChapterFile
            {
                Quality = new QualityModel(Quality.DigitalFHD, new Revision(2)),
                RelativePath = "The.Series.Title's!.C01.FHD.Digital.cbz",
                SceneName = "The.Series.Title's!.C01.FHD.Digital-GROUP",
                ReleaseGroup = "RlsGrp",
                MediaInfo = mediaInfo
            };

            _multiChapterFile = new ChapterFile
            {
                Quality = new QualityModel(Quality.DigitalFHD, new Revision(2)),
                RelativePath = "The.Series.Title's!.C01-C03.FHD.Digital.cbz",
                SceneName = "The.Series.Title's!.C01-C03.FHD.Digital-GROUP",
                ReleaseGroup = "RlsGrp",
                MediaInfo = mediaInfo,
            };

            _dailyChapterFile = new ChapterFile
            {
                Quality = new QualityModel(Quality.DigitalFHD, new Revision(2)),
                RelativePath = "The.Series.Title's!.2013.10.30.FHD.Digital.cbz",
                SceneName = "The.Series.Title's!.2013.10.30.FHD.Digital-GROUP",
                ReleaseGroup = "RlsGrp",
                MediaInfo = mediaInfo
            };

            _animeChapterFile = new ChapterFile
            {
                Quality = new QualityModel(Quality.DigitalFHD, new Revision(2)),
                RelativePath = "[RlsGroup] The Series Title's! - 001 [FHD].cbz",
                SceneName = "[RlsGroup] The Series Title's! - 001 [FHD]",
                ReleaseGroup = "RlsGrp",
                MediaInfo = mediaInfoAnime
            };

            _animeMultiChapterFile = new ChapterFile
            {
                Quality = new QualityModel(Quality.DigitalFHD, new Revision(2)),
                RelativePath = "[RlsGroup] The Series Title's! - 001 - 103 [FHD].cbz",
                SceneName = "[RlsGroup] The Series Title's! - 001 - 103 [FHD]",
                ReleaseGroup = "RlsGrp",
                MediaInfo = mediaInfoAnime
            };
        }

        public SampleResult GetStandardSample(NamingConfig nameSpec)
        {
            var result = new SampleResult
            {
                FileName = BuildSample(_singleChapter, _standardSeries, _singleChapterFile, nameSpec, _customFormats),
                Series = _standardSeries,
                Chapters = _singleChapter,
                ChapterFile = _singleChapterFile
            };

            return result;
        }

        public SampleResult GetMultiChapterSample(NamingConfig nameSpec)
        {
            var result = new SampleResult
            {
                FileName = BuildSample(_multiChapters, _standardSeries, _multiChapterFile, nameSpec, _customFormats),
                Series = _standardSeries,
                Chapters = _multiChapters,
                ChapterFile = _multiChapterFile
            };

            return result;
        }

        public SampleResult GetDailySample(NamingConfig nameSpec)
        {
            var result = new SampleResult
            {
                FileName = BuildSample(_singleChapter, _dailySeries, _dailyChapterFile, nameSpec, _customFormats),
                Series = _dailySeries,
                Chapters = _singleChapter,
                ChapterFile = _dailyChapterFile
            };

            return result;
        }

        public SampleResult GetAnimeSample(NamingConfig nameSpec)
        {
            var result = new SampleResult
            {
                FileName = BuildSample(_singleChapter, _animeSeries, _animeChapterFile, nameSpec, _customFormats),
                Series = _animeSeries,
                Chapters = _singleChapter,
                ChapterFile = _animeChapterFile
            };

            return result;
        }

        public SampleResult GetAnimeMultiChapterSample(NamingConfig nameSpec)
        {
            var result = new SampleResult
            {
                FileName = BuildSample(_multiChapters, _animeSeries, _animeMultiChapterFile, nameSpec, _customFormats),
                Series = _animeSeries,
                Chapters = _multiChapters,
                ChapterFile = _animeMultiChapterFile
            };

            return result;
        }

        public string GetSeriesFolderSample(NamingConfig nameSpec)
        {
            return _buildFileNames.GetSeriesFolder(_standardSeries, nameSpec);
        }

        public string GetVolumeFolderSample(NamingConfig nameSpec)
        {
            return _buildFileNames.GetVolumeFolder(_standardSeries, _chapter1.VolumeNumber, nameSpec);
        }

        public string GetSpecialsFolderSample(NamingConfig nameSpec)
        {
            return _buildFileNames.GetVolumeFolder(_standardSeries, 0, nameSpec);
        }

        private string BuildSample(List<Chapter> chapters, Series series, ChapterFile chapterFile, NamingConfig nameSpec, List<CustomFormat> customFormats)
        {
            try
            {
                return _buildFileNames.BuildFileName(chapters, series, chapterFile, "", nameSpec, customFormats);
            }
            catch (NamingFormatException)
            {
                return string.Empty;
            }
        }
    }
}
