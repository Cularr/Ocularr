using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Aggregation.Aggregators
{
    [TestFixture]
    public class AugmentChaptersFixture : CoreTest<AggregateChapters>
    {
        private Series _series;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew().Build();

            var augmenters = new List<Mock<IAggregateLocalWork>>
                             {
                                 new Mock<IAggregateLocalWork>()
                             };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetWorks(It.IsAny<ParsedWorkInfo>(), _series, null))
                  .Returns(Builder<Work>.CreateListOfSize(1).BuildList());

            Mocker.GetMock<IDownloadTitleParser>()
                  .Setup(s => s.PreferGrabbedWorks(It.IsAny<DownloadClientItem>(), It.IsAny<Series>(), It.IsAny<SeriesWorks>(), It.IsAny<List<Work>>()))
                  .Returns<DownloadClientItem, Series, SeriesWorks, List<Work>>((_, _, _, works) => works);

            Mocker.SetConstant(augmenters.Select(c => c.Object));
        }

        [Test]
        public void should_not_use_folder_for_full_volume()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("Series.Title.V01C01");
            var folderChapterInfo = Parser.Parser.ParseTitle("Series.Title.V01");
            var localWork = new LocalWork
            {
                FileChapterInfo = fileChapterInfo,
                FolderChapterInfo = folderChapterInfo,
                Path = @"C:\Test\Unsorted Comic\Series.Title.V01\Series.Title.V01C01.cbz".AsOsAgnostic(),
                Series = _series
            };

            Subject.Aggregate(localWork, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetWorks(fileChapterInfo, _series, null), Times.Once());
        }

        [Test]
        public void should_not_take_file_as_chapter_part_when_download_maps_it_to_partial_chapter()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("Series Title - Chapter 180 Part 2");
            var downloadClientChapterInfo = Parser.Parser.ParseTitle("Series Title - Chapter 180 Part 2");
            var localWork = new LocalWork
            {
                FileChapterInfo = fileChapterInfo,
                DownloadClientChapterInfo = downloadClientChapterInfo,
                Path = @"C:\Test\Unsorted Comic\Series Title - Chapter 180 Part 2.cbz".AsOsAgnostic(),
                Series = _series
            };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetWorks(downloadClientChapterInfo, _series, null))
                  .Returns(new List<Work> { new() { Id = 2, Kind = WorkKind.PartialChapter, Number = 180.2m } });

            Subject.Aggregate(localWork, null);

            localWork.ChapterPartInfo.Should().BeNull();
        }

        [Test]
        public void should_hand_isbns_of_the_file_to_work_mapping()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("Series.Title.V01");
            var localWork = new LocalWork
            {
                FileChapterInfo = fileChapterInfo,
                Path = @"C:\Test\Unsorted Comic\Series.Title.V01.cbz".AsOsAgnostic(),
                Series = _series,
                Evidence = new LocalWorkEvidence { Isbns = new List<string> { "9781234567897" } }
            };

            Subject.Aggregate(localWork, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetWorks(It.Is<ParsedWorkInfo>(i => i.Isbns.Contains("9781234567897")), _series, null), Times.Once());
        }

        [Test]
        public void should_read_isbns_of_full_volume_file_without_evidence()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("Series.Title.V01");
            var path = @"C:\Test\Unsorted Comic\Series.Title.V01.cbz".AsOsAgnostic();
            var localWork = new LocalWork { FileChapterInfo = fileChapterInfo, Path = path, Series = _series, MediaInfo = new ComicMediaInfoModel() };

            Mocker.GetMock<IEvidenceReader>()
                  .Setup(s => s.Read(path))
                  .Returns(new LocalWorkEvidence { Isbns = new List<string> { "9781234567897" } });

            Subject.Aggregate(localWork, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetWorks(It.Is<ParsedWorkInfo>(i => i.Isbns.Contains("9781234567897")), _series, null), Times.Once());
        }

        [Test]
        public void should_hand_tag_language_of_the_file_to_work_mapping()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("Series.Title.V01");
            var localWork = new LocalWork
            {
                FileChapterInfo = fileChapterInfo,
                Path = @"C:\Test\Unsorted Comic\Series.Title.V01.cbz".AsOsAgnostic(),
                Series = _series,
                MediaInfo = new ComicMediaInfoModel { LanguageISO = "en" }
            };

            Subject.Aggregate(localWork, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetWorks(It.Is<ParsedWorkInfo>(i => i.FallbackLanguage == Language.English), _series, null), Times.Once());
        }

        [Test]
        public void should_hand_regional_tag_language_to_work_mapping()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("Series.Title.V01");
            var localWork = new LocalWork
            {
                FileChapterInfo = fileChapterInfo,
                Path = @"C:\Test\Unsorted Comic\Series.Title.V01.cbz".AsOsAgnostic(),
                Series = _series,
                MediaInfo = new ComicMediaInfoModel { LanguageISO = "de-AT" }
            };

            Subject.Aggregate(localWork, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetWorks(It.Is<ParsedWorkInfo>(i => i.FallbackLanguage == Language.German), _series, null), Times.Once());
        }

        [Test]
        public void should_not_use_evidence_language_when_comic_file_was_not_analysed()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("Series.Title.V01");
            var localWork = new LocalWork
            {
                FileChapterInfo = fileChapterInfo,
                Path = @"C:\Test\Unsorted Comic\Series.Title.V01.cbz".AsOsAgnostic(),
                Series = _series,
                Evidence = new LocalWorkEvidence { Language = "en" }
            };

            Subject.Aggregate(localWork, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetWorks(It.Is<ParsedWorkInfo>(i => i.FallbackLanguage == null), _series, null), Times.Once());
        }

        [Test]
        public void should_not_read_isbns_when_comic_file_was_not_analysed()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("Series.Title.V01");
            var localWork = new LocalWork { FileChapterInfo = fileChapterInfo, Path = @"C:\Test\Unsorted Comic\Series.Title.V01.cbz".AsOsAgnostic(), Series = _series };

            Subject.Aggregate(localWork, null);

            Mocker.GetMock<IEvidenceReader>()
                  .Verify(v => v.Read(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_hand_download_title_language_to_work_mapping_when_tag_has_none()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("Series.Title.V01");
            var localWork = new LocalWork
            {
                FileChapterInfo = fileChapterInfo,
                DownloadClientChapterInfo = new ParsedWorkInfo { FullVolume = true, Languages = new List<Language> { Language.German } },
                FolderChapterInfo = new ParsedWorkInfo { FullVolume = true, Languages = new List<Language> { Language.French } },
                Path = @"C:\Test\Unsorted Comic\Series.Title.V01.cbz".AsOsAgnostic(),
                Series = _series
            };

            Subject.Aggregate(localWork, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetWorks(It.Is<ParsedWorkInfo>(i => i.FallbackLanguage == Language.German), _series, null), Times.Once());
        }

        [Test]
        public void should_hand_grabbed_language_to_work_mapping_when_titles_have_none()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("Series.Title.V01");
            var localWork = new LocalWork
            {
                FileChapterInfo = fileChapterInfo,
                DownloadClientChapterInfo = new ParsedWorkInfo { FullVolume = true, Languages = new List<Language>(), FallbackLanguage = Language.German },
                Path = @"C:\Test\Unsorted Comic\Series.Title.V01.cbz".AsOsAgnostic(),
                Series = _series
            };

            Subject.Aggregate(localWork, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetWorks(It.Is<ParsedWorkInfo>(i => i.FallbackLanguage == Language.German), _series, null), Times.Once());
        }

        [Test]
        public void should_hand_folder_language_to_work_mapping_when_tag_has_none()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("Series.Title.V01");
            var localWork = new LocalWork
            {
                FileChapterInfo = fileChapterInfo,
                FolderChapterInfo = new ParsedWorkInfo { FullVolume = true, Languages = new List<Language> { Language.Unknown, Language.French } },
                Path = @"C:\Test\Unsorted Comic\Series.Title.V01.cbz".AsOsAgnostic(),
                Series = _series
            };

            Subject.Aggregate(localWork, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetWorks(It.Is<ParsedWorkInfo>(i => i.FallbackLanguage == Language.French), _series, null), Times.Once());
        }

        [Test]
        public void should_read_isbns_of_full_volume_comic_folder_without_evidence()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("Series.Title.V01");
            var path = @"C:\Test\Unsorted Comic\Series.Title.V01".AsOsAgnostic();
            var localWork = new LocalWork { FileChapterInfo = fileChapterInfo, Path = path, Series = _series, MediaInfo = new ComicMediaInfoModel() };

            Mocker.GetMock<IEvidenceReader>()
                  .Setup(s => s.Read(path))
                  .Returns(new LocalWorkEvidence { Isbns = new List<string> { "9781234567897" } });

            Subject.Aggregate(localWork, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetWorks(It.Is<ParsedWorkInfo>(i => i.Isbns.Contains("9781234567897")), _series, null), Times.Once());
        }

        [Test]
        public void should_map_chapters_with_series_works_of_the_import()
        {
            var seriesWorks = new SeriesWorks();
            var fileChapterInfo = Parser.Parser.ParseTitle("Series.Title.V01C01");
            var localWork = new LocalWork
            {
                FileChapterInfo = fileChapterInfo,
                Path = @"C:\Test\Unsorted Comic\Series.Title.V01C01.cbz".AsOsAgnostic(),
                Series = _series,
                SeriesWorks = seriesWorks
            };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetWorks(fileChapterInfo, _series, seriesWorks))
                  .Returns(Builder<Work>.CreateListOfSize(1).BuildList());

            Subject.Aggregate(localWork, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetWorks(fileChapterInfo, _series, seriesWorks), Times.Once());
            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetWorks(It.IsAny<ParsedWorkInfo>(), It.IsAny<Series>()), Times.Never());
        }

        [Test]
        public void should_not_use_folder_when_it_contains_more_than_one_valid_video_file()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("Series.Title.V01C01");
            var folderChapterInfo = Parser.Parser.ParseTitle("Series.Title.V01");
            var localWork = new LocalWork
            {
                FileChapterInfo = fileChapterInfo,
                FolderChapterInfo = folderChapterInfo,
                Path = @"C:\Test\Unsorted Comic\Series.Title.V01\Series.Title.V01C01.cbz".AsOsAgnostic(),
                Series = _series,
                OtherMediaFiles = true
            };

            Subject.Aggregate(localWork, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetWorks(fileChapterInfo, _series, null), Times.Once());
        }

        [Test]
        public void should_not_use_folder_name_if_file_name_is_scene_name()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("Series.Title.V01C01");
            var folderChapterInfo = Parser.Parser.ParseTitle("Series.Title.V01C01");
            var localWork = new LocalWork
            {
                FileChapterInfo = fileChapterInfo,
                FolderChapterInfo = folderChapterInfo,
                Path = @"C:\Test\Unsorted Comic\Series.Title.V01C01\Series.Title.V01C01.Digital-Ocularr.cbz".AsOsAgnostic(),
                Series = _series
            };

            Subject.Aggregate(localWork, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetWorks(fileChapterInfo, _series, null), Times.Once());
        }

        [Test]
        public void should_use_folder_when_only_one_video_file()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("Series.Title.V01C01");
            var folderChapterInfo = Parser.Parser.ParseTitle("Series.Title.V01C01");
            var localWork = new LocalWork
            {
                FileChapterInfo = fileChapterInfo,
                FolderChapterInfo = folderChapterInfo,
                Path = @"C:\Test\Unsorted Comic\Series.Title.V01C01\Series.Title.V01C01.cbz".AsOsAgnostic(),
                Series = _series
            };

            Subject.Aggregate(localWork, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetWorks(folderChapterInfo, _series, null), Times.Once());
        }

        [Test]
        public void should_use_file_when_folder_is_absolute_and_file_is_not()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("Series.Title.V01C01");
            var folderChapterInfo = Parser.Parser.ParseTitle("Series.Title.001");
            var localWork = new LocalWork
            {
                FileChapterInfo = fileChapterInfo,
                FolderChapterInfo = folderChapterInfo,
                Path = @"C:\Test\Unsorted Comic\Series.Title.001\Series.Title.V01C01.cbz".AsOsAgnostic(),
                Series = _series
            };

            Subject.Aggregate(localWork, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetWorks(fileChapterInfo, _series, null), Times.Once());
        }

        [Test]
        public void should_use_special_info_when_not_null()
        {
            var fileChapterInfo = Parser.Parser.ParseTitle("V00C01");
            var specialChapterInfo = fileChapterInfo.JsonClone();

            var localWork = new LocalWork
            {
                FileChapterInfo = fileChapterInfo,
                Path = @"C:\Test\Series\Series\Specials\V00C01.cbz".AsOsAgnostic(),
                Series = _series
            };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetWorks(fileChapterInfo, _series, null))
                  .Returns(new List<Work>());

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.ParseSpecialChapterTitle(fileChapterInfo, It.IsAny<string>(), _series))
                  .Returns(specialChapterInfo);

            Subject.Aggregate(localWork, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetWorks(specialChapterInfo, _series, null), Times.Once());
        }
    }
}
