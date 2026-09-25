using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators;
using NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators.Augmenters.Language;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Aggregation.Aggregators
{
    [TestFixture]
    public class AggregateLanguageFixture : CoreTest<AggregateLanguage>
    {
        private LocalChapter _localChapter;
        private Series _series;
        private string _simpleReleaseTitle = "Series.Title.S01E01.xyz-RlsGroup";

        [SetUp]
        public void Setup()
        {
            var chapters = Builder<Chapter>.CreateListOfSize(1)
                                           .BuildList();

            _series = Builder<Series>.CreateNew()
                       .With(m => m.OriginalLanguage = Language.English)
                       .Build();

            _localChapter = Builder<LocalChapter>.CreateNew()
                                                 .With(l => l.DownloadClientChapterInfo = null)
                                                 .With(l => l.FolderChapterInfo = null)
                                                 .With(l => l.FileChapterInfo = null)
                                                 .With(l => l.Chapters = chapters)
                                                 .With(l => l.Series = _series)
                                                 .Build();
        }

        private void GivenAugmenters(List<Language> fileNameLanguages, List<Language> folderNameLanguages, List<Language> clientLanguages, List<Language> mediaInfoLanguages)
        {
            var fileNameAugmenter = new Mock<IAugmentLanguage>();
            var folderNameAugmenter = new Mock<IAugmentLanguage>();
            var clientInfoAugmenter = new Mock<IAugmentLanguage>();
            var mediaInfoAugmenter = new Mock<IAugmentLanguage>();

            fileNameAugmenter.Setup(s => s.AugmentLanguage(It.IsAny<LocalChapter>(), It.IsAny<DownloadClientItem>()))
                   .Returns(new AugmentLanguageResult(fileNameLanguages, Confidence.Filename));

            folderNameAugmenter.Setup(s => s.AugmentLanguage(It.IsAny<LocalChapter>(), It.IsAny<DownloadClientItem>()))
                   .Returns(new AugmentLanguageResult(folderNameLanguages, Confidence.Foldername));

            clientInfoAugmenter.Setup(s => s.AugmentLanguage(It.IsAny<LocalChapter>(), It.IsAny<DownloadClientItem>()))
                   .Returns(new AugmentLanguageResult(clientLanguages, Confidence.DownloadClientItem));

            mediaInfoAugmenter.Setup(s => s.AugmentLanguage(It.IsAny<LocalChapter>(), It.IsAny<DownloadClientItem>()))
                   .Returns(new AugmentLanguageResult(mediaInfoLanguages, Confidence.MediaInfo));

            var mocks = new List<Mock<IAugmentLanguage>> { fileNameAugmenter, folderNameAugmenter, clientInfoAugmenter, mediaInfoAugmenter };

            Mocker.SetConstant<IEnumerable<IAugmentLanguage>>(mocks.Select(c => c.Object));
        }

        private ParsedChapterInfo GetParsedChapterInfo(List<Language> languages, string releaseTitle)
        {
            return new ParsedChapterInfo
                   {
                       Languages = languages,
                       ReleaseTitle = releaseTitle
                   };
        }

        [Test]
        public void should_return_default_if_no_info_is_known()
        {
            var result = Subject.Aggregate(_localChapter, null);

            result.Languages.Should().Contain(_series.OriginalLanguage);
        }

        [Test]
        public void should_return_file_language_when_only_file_info_is_known()
        {
            _localChapter.FileChapterInfo = GetParsedChapterInfo(new List<Language> { Language.French }, _simpleReleaseTitle);

            GivenAugmenters(new List<Language> { Language.French },
                null,
                null,
                null);

            Subject.Aggregate(_localChapter, null).Languages.Should().Equal(_localChapter.FileChapterInfo.Languages);
        }

        [Test]
        public void should_return_folder_language_when_folder_info_is_known()
        {
            _localChapter.FolderChapterInfo = GetParsedChapterInfo(new List<Language> { Language.German }, _simpleReleaseTitle);
            _localChapter.FileChapterInfo = GetParsedChapterInfo(new List<Language> { Language.French }, _simpleReleaseTitle);

            GivenAugmenters(new List<Language> { Language.French },
                new List<Language> { Language.German },
                null,
                null);

            Subject.Aggregate(_localChapter, null).Languages.Should().Equal(_localChapter.FolderChapterInfo.Languages);
        }

        [Test]
        public void should_return_download_client_item_language_when_download_client_item_info_is_known()
        {
            _localChapter.DownloadClientChapterInfo = GetParsedChapterInfo(new List<Language> { Language.Spanish }, _simpleReleaseTitle);
            _localChapter.FolderChapterInfo = GetParsedChapterInfo(new List<Language> { Language.German }, _simpleReleaseTitle);
            _localChapter.FileChapterInfo = GetParsedChapterInfo(new List<Language> { Language.French }, _simpleReleaseTitle);

            GivenAugmenters(new List<Language> { Language.French },
                new List<Language> { Language.German },
                new List<Language> { Language.Spanish },
                null);

            Subject.Aggregate(_localChapter, null).Languages.Should().Equal(_localChapter.DownloadClientChapterInfo.Languages);
        }

        [Test]
        public void should_return_file_language_when_file_language_is_higher_than_others()
        {
            _localChapter.DownloadClientChapterInfo = GetParsedChapterInfo(new List<Language> { Language.Unknown }, _simpleReleaseTitle);
            _localChapter.FolderChapterInfo = GetParsedChapterInfo(new List<Language> { Language.Unknown }, _simpleReleaseTitle);
            _localChapter.FileChapterInfo = GetParsedChapterInfo(new List<Language> { Language.French }, _simpleReleaseTitle);

            GivenAugmenters(new List<Language> { Language.French },
                new List<Language> { Language.Unknown },
                new List<Language> { Language.Unknown },
                null);

            Subject.Aggregate(_localChapter, null).Languages.Should().Contain(_localChapter.FileChapterInfo.Languages);
        }

        [Test]
        public void should_return_multi_language()
        {
            GivenAugmenters(new List<Language> { Language.Unknown },
                            new List<Language> { Language.French, Language.German },
                            new List<Language> { Language.Unknown },
                            null);

            Subject.Aggregate(_localChapter, null).Languages.Should().Equal(new List<Language> { Language.French, Language.German });
        }

        [Test]
        public void should_use_mediainfo_over_others()
        {
            GivenAugmenters(new List<Language> { Language.Unknown },
                            new List<Language> { Language.French, Language.German },
                            new List<Language> { Language.Unknown },
                            new List<Language> { Language.Japanese, Language.English });

            Subject.Aggregate(_localChapter, null).Languages.Should().Equal(new List<Language> { Language.Japanese, Language.English });
        }

        [Test]
        public void should_return_english_if_parsed_language_is_in_chapter_title_and_release_title_contains_chapter_title()
        {
            _localChapter.Chapters.First().Title = "The Swedish Job";
            _localChapter.FileChapterInfo = GetParsedChapterInfo(new List<Language> { Language.Swedish }, "Series.Title.S01E01.The.Swedish.Job.720p.WEB-DL-RlsGrp");

            GivenAugmenters(new List<Language> { },
                            null,
                            null,
                            null);

            Subject.Aggregate(_localChapter, null).Languages.Should().Contain(Language.English);
        }

        [Test]
        public void should_return_parsed_if_parsed_language_is_not_chapter_title_and_release_title_contains_chapter_title()
        {
            _localChapter.Chapters.First().Title = "The Swedish Job";
            _localChapter.FileChapterInfo = GetParsedChapterInfo(new List<Language> { Language.French }, "Series.Title.S01E01.The.Swedish.Job.720p.WEB-DL-RlsGrp");

            GivenAugmenters(new List<Language> { Language.French },
                null,
                null,
                null);

            Subject.Aggregate(_localChapter, null).Languages.Should().Contain(_localChapter.FileChapterInfo.Languages);
        }
    }
}
