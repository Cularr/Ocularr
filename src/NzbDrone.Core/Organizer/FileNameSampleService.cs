using System;
using System.Collections.Generic;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Works;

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
        string GetEditionFolderSample(NamingConfig nameSpec);
        string GetVolumeFolderSample(NamingConfig nameSpec);
        string GetSpecialsFolderSample(NamingConfig nameSpec);
    }

    public class FileNameSampleService : IFilenameSampleService
    {
        private readonly IBuildFileNames _buildFileNames;
        private static Series _hierarchicalSeries;
        private static Series _chronologicalSeries;
        private static Series _sequentialSeries;
        private static Work _chapter1;
        private static Work _chapter2;
        private static Work _chapter3;
        private static List<Work> _singleChapter;
        private static List<Work> _multiChapters;
        private static WorkFile _singleWorkFile;
        private static WorkFile _multiWorkFile;
        private static WorkFile _chronologicalWorkFile;
        private static WorkFile _sequentialWorkFile;
        private static WorkFile _sequentialMultiWorkFile;
        private static List<CustomFormat> _customFormats;
        private static WorkCollection _edition;

        public FileNameSampleService(IBuildFileNames buildFileNames)
        {
            _buildFileNames = buildFileNames;

            _hierarchicalSeries = new Series
            {
                Ordering = Order.Hierarchical,
                Title = "The Series Title's!",
                Year = 2010,
                ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000012345"),
                Status = SeriesStatusType.Ongoing,
                SeriesType = SeriesType.Comic,
                ContentRating = "Safe",
                Genres = ["Action", "Adventure"],
                Publishers = [new SeriesPublisher { Name = "Publisher Name", Type = PublisherType.Original }],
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
                ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000012345")
            };

            _sequentialSeries = new Series
            {
                Ordering = Order.Sequential,
                Title = "The Series Title's!",
                Year = 2010,
                ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000012345"),
                Status = SeriesStatusType.Ongoing,
                SeriesType = SeriesType.Manga,
                ContentRating = "Safe",
                Genres = ["Action", "Adventure"],
                Publishers = [new SeriesPublisher { Name = "Japanese Publisher", Type = PublisherType.Original }],
                Creators =
                [
                    new Creator { Name = "Tanaka, Yuki", OriginalName = "田中ゆき", Roles = [CreatorRole.StoryAndArt] }
                ]
            };

            _edition = new WorkCollection
            {
                EditionName = "Deluxe Edition",
                Medium = WorkCollectionMedium.Hardcover,
                Language = "de"
            };

            _chapter1 = new Work
            {
                VolumeNumber = 1,
                Number = 1,
                Title = "Chapter Title (1)",
                ReleaseDate = "2013-10-30",
                AbsoluteNumber = 1,
                PageCount = 24
            };

            _chapter2 = new Work
            {
                VolumeNumber = 1,
                Number = 2,
                Title = "Chapter Title (2)",
                AbsoluteNumber = 2,
                PageCount = 22
            };

            _chapter3 = new Work
            {
                VolumeNumber = 1,
                Number = 3,
                Title = "Chapter Title (3)",
                AbsoluteNumber = 3,
                PageCount = 20
            };

            _singleChapter = new List<Work> { _chapter1 };
            _multiChapters = new List<Work> { _chapter1, _chapter2, _chapter3 };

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

            var mediaInfoSequential = new ComicMediaInfoModel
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
                TranslationType = TranslationType.Fan,
                IsRightToLeft = true
            };

            _customFormats = new List<CustomFormat>
            {
                new CustomFormat
                {
                    Name = "Colored",
                    IncludeCustomFormatWhenRenaming = true
                },
                new CustomFormat
                {
                    Name = "English",
                    IncludeCustomFormatWhenRenaming = true
                }
            };

            _singleWorkFile = new WorkFile
            {
                Quality = new QualityModel(Quality.DigitalHQ, new Revision(2)),
                RelativePath = "The.Series.Title's!.v01.c01.FHD.Digital.cbz",
                SceneName = "The.Series.Title's!.v01.c01.FHD.Digital-GROUP",
                ReleaseGroup = "RlsGrp",
                MediaInfo = mediaInfo,
                ReleaseType = ReleaseType.SingleChapter
            };

            _multiWorkFile = new WorkFile
            {
                Quality = new QualityModel(Quality.DigitalHQ, new Revision(2)),
                RelativePath = "The.Series.Title's!.v01.c01-c03.FHD.Digital.cbz",
                SceneName = "The.Series.Title's!.v01.c01-c03.FHD.Digital-GROUP",
                ReleaseGroup = "RlsGrp",
                MediaInfo = mediaInfo,
                ReleaseType = ReleaseType.MultiChapter
            };

            _chronologicalWorkFile = new WorkFile
            {
                Quality = new QualityModel(Quality.DigitalHQ, new Revision(2)),
                RelativePath = "The.Series.Title's!.2013.10.30.FHD.Digital.cbz",
                SceneName = "The.Series.Title's!.2013.10.30.FHD.Digital-GROUP",
                ReleaseGroup = "RlsGrp",
                MediaInfo = mediaInfo,
                ReleaseType = ReleaseType.SingleChapter
            };

            _sequentialWorkFile = new WorkFile
            {
                Quality = new QualityModel(Quality.DigitalHQ, new Revision(2)),
                RelativePath = "[RlsGroup] The Series Title's! - 001 [FHD].cbz",
                SceneName = "[RlsGroup] The Series Title's! - 001 [FHD]",
                ReleaseGroup = "RlsGrp",
                MediaInfo = mediaInfoSequential,
                ReleaseType = ReleaseType.SingleChapter
            };

            _sequentialMultiWorkFile = new WorkFile
            {
                Quality = new QualityModel(Quality.DigitalHQ, new Revision(2)),
                RelativePath = "[RlsGroup] The Series Title's! - 001 - 103 [FHD].cbz",
                SceneName = "[RlsGroup] The Series Title's! - 001 - 103 [FHD]",
                ReleaseGroup = "RlsGrp",
                MediaInfo = mediaInfoSequential,
                ReleaseType = ReleaseType.MultiChapter
            };
        }

        public SampleResult GetHierarchicalSample(NamingConfig nameSpec)
        {
            var result = new SampleResult
            {
                FileName = BuildSample(_singleChapter, _hierarchicalSeries, _singleWorkFile, nameSpec, _customFormats),
                Series = _hierarchicalSeries,
                Works = _singleChapter,
                WorkFile = _singleWorkFile
            };

            return result;
        }

        public SampleResult GetMultiChapterSample(NamingConfig nameSpec)
        {
            var result = new SampleResult
            {
                FileName = BuildSample(_multiChapters, _hierarchicalSeries, _multiWorkFile, nameSpec, _customFormats),
                Series = _hierarchicalSeries,
                Works = _multiChapters,
                WorkFile = _multiWorkFile
            };

            return result;
        }

        public SampleResult GetChronologicalSample(NamingConfig nameSpec)
        {
            var result = new SampleResult
            {
                FileName = BuildSample(_singleChapter, _chronologicalSeries, _chronologicalWorkFile, nameSpec, _customFormats),
                Series = _chronologicalSeries,
                Works = _singleChapter,
                WorkFile = _chronologicalWorkFile
            };

            return result;
        }

        public SampleResult GetSequentialSample(NamingConfig nameSpec)
        {
            var result = new SampleResult
            {
                FileName = BuildSample(_singleChapter, _sequentialSeries, _sequentialWorkFile, nameSpec, _customFormats),
                Series = _sequentialSeries,
                Works = _singleChapter,
                WorkFile = _sequentialWorkFile
            };

            return result;
        }

        public SampleResult GetSequentialMultiChapterSample(NamingConfig nameSpec)
        {
            var result = new SampleResult
            {
                FileName = BuildSample(_multiChapters, _sequentialSeries, _sequentialMultiWorkFile, nameSpec, _customFormats),
                Series = _sequentialSeries,
                Works = _multiChapters,
                WorkFile = _sequentialMultiWorkFile
            };

            return result;
        }

        public string GetSeriesFolderSample(NamingConfig nameSpec)
        {
            return _buildFileNames.GetSeriesFolder(_hierarchicalSeries, nameSpec);
        }

        public string GetEditionFolderSample(NamingConfig nameSpec)
        {
            return _buildFileNames.GetEditionFolder(_hierarchicalSeries, _edition, nameSpec);
        }

        public string GetVolumeFolderSample(NamingConfig nameSpec)
        {
            return _buildFileNames.GetVolumeFolder(_hierarchicalSeries, _chapter1.VolumeNumber ?? 0, "Part 1", nameSpec, _edition);
        }

        public string GetSpecialsFolderSample(NamingConfig nameSpec)
        {
            return _buildFileNames.GetVolumeFolder(_hierarchicalSeries, 0, nameSpec, _edition);
        }

        private string BuildSample(List<Work> chapters, Series series, WorkFile workFile, NamingConfig nameSpec, List<CustomFormat> customFormats)
        {
            try
            {
                return _buildFileNames.BuildFileName(chapters, series, workFile, "", nameSpec, customFormats, _edition);
            }
            catch (NamingFormatException)
            {
                return string.Empty;
            }
        }
    }
}
