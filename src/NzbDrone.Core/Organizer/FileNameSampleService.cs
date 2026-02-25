using System.Collections.Generic;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.Organizer
{
    public interface IFilenameSampleService
    {
        SampleResult GetHierarchicalSample(NamingConfig nameSpec);
        SampleResult GetMultiChapterSample(NamingConfig nameSpec);
        SampleResult GetChronologicalSample(NamingConfig nameSpec);
        SampleResult GetSequentialSample(NamingConfig nameSpec);
        SampleResult GetSequentialMultiChapterSample(NamingConfig nameSpec);
        string GetSeriesFolderSample(NamingConfig nameSpec);
        string GetVolumeFolderSample(NamingConfig nameSpec);
        string GetSpecialsFolderSample(NamingConfig nameSpec);
    }

    public class FileNameSampleService : IFilenameSampleService
    {
        private readonly IBuildFileNames _buildFileNames;
        private static Series _hierarchicalSeries;
        private static Series _chronologicalSeries;
        private static Series _sequentialSeries;
        private static Chapter _chapter1;
        private static Chapter _chapter2;
        private static Chapter _chapter3;
        private static List<Chapter> _singleChapter;
        private static List<Chapter> _multiChapters;
        private static ChapterFile _singleChapterFile;
        private static ChapterFile _multiChapterFile;
        private static ChapterFile _chronologicalChapterFile;
        private static ChapterFile _sequentialChapterFile;
        private static ChapterFile _sequentialMultiChapterFile;
        private static List<CustomFormat> _customFormats;

        public FileNameSampleService(IBuildFileNames buildFileNames)
        {
            _buildFileNames = buildFileNames;

            _hierarchicalSeries = new Series
            {
                Ordering = Order.Hierarchical,
                Title = "The Series Title's!",
                Year = 2010,
                BakaId = 12345,
                Status = SeriesStatusType.Ongoing,
                SeriesType = SeriesType.Comic,
                ContentRating = "Safe",
                Genres = ["Action", "Adventure"],
                Publishers = ["Publisher Name"],
                Creators =
                [
                    new Creator { Name = "Smith, John", Roles = [CreatorRole.Story] },
                    new Creator { Name = "Doe, Jane", OriginalName = "ドウ・ジェーン", Roles = [CreatorRole.Art] }
                ]
            };

            _chronologicalSeries = new Series
            {
                Ordering = Order.Chronological,
                Title = "The Series Title's!",
                Year = 2010,
                BakaId = 12345
            };

            _sequentialSeries = new Series
            {
                Ordering = Order.Sequential,
                Title = "The Series Title's!",
                Year = 2010,
                BakaId = 12345,
                Status = SeriesStatusType.Ongoing,
                SeriesType = SeriesType.Manga,
                ContentRating = "Safe",
                Genres = ["Action", "Adventure"],
                Publishers = ["Japanese Publisher"],
                Creators =
                [
                    new Creator { Name = "Tanaka, Yuki", OriginalName = "田中ゆき", Roles = [CreatorRole.StoryAndArt] }
                ]
            };

            _chapter1 = new Chapter
            {
                VolumeNumber = 1,
                ChapterNumber = 1,
                Title = "Chapter Title (1)",
                ReleaseDate = "2013-10-30",
                AbsoluteChapterNumber = 1,
                PageCount = 24
            };

            _chapter2 = new Chapter
            {
                VolumeNumber = 1,
                ChapterNumber = 2,
                Title = "Chapter Title (2)",
                AbsoluteChapterNumber = 2,
                PageCount = 22
            };

            _chapter3 = new Chapter
            {
                VolumeNumber = 1,
                ChapterNumber = 3,
                Title = "Chapter Title (3)",
                AbsoluteChapterNumber = 3,
                PageCount = 20
            };

            _singleChapter = new List<Chapter> { _chapter1 };
            _multiChapters = new List<Chapter> { _chapter1, _chapter2, _chapter3 };

            var mediaInfo = new ComicMediaInfoModel
            {
                ContainerFormat = "cbz",
                ImageFormat = "JPEG",
                PageCount = 24,
                ImageWidth = 1920,
                ImageHeight = 2560,
                ColorProfile = ComicColorProfile.StandardRGB,
                LanguageISO = "en",
                Publisher = "Publisher Name",
                Writers = "Writer Name"
            };

            var mediaInfoAnime = new ComicMediaInfoModel
            {
                ContainerFormat = "cbz",
                ImageFormat = "PNG",
                PageCount = 32,
                ImageWidth = 1920,
                ImageHeight = 2720,
                ColorProfile = ComicColorProfile.Grayscale,
                LanguageISO = "ja",
                Publisher = "Japanese Publisher",
                Writers = "Manga Author",
                IsRightToLeft = true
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
                MediaInfo = mediaInfo,
                ReleaseType = ReleaseType.SingleChapter
            };

            _multiChapterFile = new ChapterFile
            {
                Quality = new QualityModel(Quality.DigitalFHD, new Revision(2)),
                RelativePath = "The.Series.Title's!.C01-C03.FHD.Digital.cbz",
                SceneName = "The.Series.Title's!.C01-C03.FHD.Digital-GROUP",
                ReleaseGroup = "RlsGrp",
                MediaInfo = mediaInfo,
                ReleaseType = ReleaseType.MultiChapter
            };

            _chronologicalChapterFile = new ChapterFile
            {
                Quality = new QualityModel(Quality.DigitalFHD, new Revision(2)),
                RelativePath = "The.Series.Title's!.2013.10.30.FHD.Digital.cbz",
                SceneName = "The.Series.Title's!.2013.10.30.FHD.Digital-GROUP",
                ReleaseGroup = "RlsGrp",
                MediaInfo = mediaInfo,
                ReleaseType = ReleaseType.SingleChapter
            };

            _sequentialChapterFile = new ChapterFile
            {
                Quality = new QualityModel(Quality.DigitalFHD, new Revision(2)),
                RelativePath = "[RlsGroup] The Series Title's! - 001 [FHD].cbz",
                SceneName = "[RlsGroup] The Series Title's! - 001 [FHD]",
                ReleaseGroup = "RlsGrp",
                MediaInfo = mediaInfoAnime,
                ReleaseType = ReleaseType.SingleChapter
            };

            _sequentialMultiChapterFile = new ChapterFile
            {
                Quality = new QualityModel(Quality.DigitalFHD, new Revision(2)),
                RelativePath = "[RlsGroup] The Series Title's! - 001 - 103 [FHD].cbz",
                SceneName = "[RlsGroup] The Series Title's! - 001 - 103 [FHD]",
                ReleaseGroup = "RlsGrp",
                MediaInfo = mediaInfoAnime,
                ReleaseType = ReleaseType.MultiChapter
            };
        }

        public SampleResult GetHierarchicalSample(NamingConfig nameSpec)
        {
            var result = new SampleResult
            {
                FileName = BuildSample(_singleChapter, _hierarchicalSeries, _singleChapterFile, nameSpec, _customFormats),
                Series = _hierarchicalSeries,
                Chapters = _singleChapter,
                ChapterFile = _singleChapterFile
            };

            return result;
        }

        public SampleResult GetMultiChapterSample(NamingConfig nameSpec)
        {
            var result = new SampleResult
            {
                FileName = BuildSample(_multiChapters, _hierarchicalSeries, _multiChapterFile, nameSpec, _customFormats),
                Series = _hierarchicalSeries,
                Chapters = _multiChapters,
                ChapterFile = _multiChapterFile
            };

            return result;
        }

        public SampleResult GetChronologicalSample(NamingConfig nameSpec)
        {
            var result = new SampleResult
            {
                FileName = BuildSample(_singleChapter, _chronologicalSeries, _chronologicalChapterFile, nameSpec, _customFormats),
                Series = _chronologicalSeries,
                Chapters = _singleChapter,
                ChapterFile = _chronologicalChapterFile
            };

            return result;
        }

        public SampleResult GetSequentialSample(NamingConfig nameSpec)
        {
            var result = new SampleResult
            {
                FileName = BuildSample(_singleChapter, _sequentialSeries, _sequentialChapterFile, nameSpec, _customFormats),
                Series = _sequentialSeries,
                Chapters = _singleChapter,
                ChapterFile = _sequentialChapterFile
            };

            return result;
        }

        public SampleResult GetSequentialMultiChapterSample(NamingConfig nameSpec)
        {
            var result = new SampleResult
            {
                FileName = BuildSample(_multiChapters, _sequentialSeries, _sequentialMultiChapterFile, nameSpec, _customFormats),
                Series = _sequentialSeries,
                Chapters = _multiChapters,
                ChapterFile = _sequentialMultiChapterFile
            };

            return result;
        }

        public string GetSeriesFolderSample(NamingConfig nameSpec)
        {
            return _buildFileNames.GetSeriesFolder(_hierarchicalSeries, nameSpec);
        }

        public string GetVolumeFolderSample(NamingConfig nameSpec)
        {
            return _buildFileNames.GetVolumeFolder(_hierarchicalSeries, _chapter1.VolumeNumber, nameSpec);
        }

        public string GetSpecialsFolderSample(NamingConfig nameSpec)
        {
            return _buildFileNames.GetVolumeFolder(_hierarchicalSeries, 0, nameSpec);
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
