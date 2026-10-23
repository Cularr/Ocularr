using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download.Aggregation.Aggregators;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Indexers.TorrentRss;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.Download.Aggregation.Aggregators
{
    [TestFixture]
    public class AggregateLanguagesFixture : CoreTest<AggregateLanguages>
    {
        private readonly string _simpleReleaseTitle = "Series.Title.V01C01.xyz-RlsGroup";
        private RemoteWork _remoteWork;
        private Series _series;

        [SetUp]
        public void Setup()
        {
            var chapters = Builder<Work>.CreateListOfSize(1)
                                        .BuildList();

            _series = Builder<Series>.CreateNew()
                       .With(m => m.OriginalLanguage = Language.English)
                       .Build();

            _remoteWork = Builder<RemoteWork>.CreateNew()
                                             .With(l => l.ParsedWorkInfo = null)
                                             .With(l => l.Works = chapters)
                                             .With(l => l.Series = _series)
                                             .With(l => l.Release = new ReleaseInfo())
                                             .Build();
        }

        private ParsedWorkInfo GetParsedWorkInfo(List<Language> languages, string releaseTitle, string releaseTokens = "")
        {
            return new ParsedWorkInfo
            {
                Languages = languages,
                ReleaseTitle = releaseTitle,
                ReleaseTokens = releaseTokens
            };
        }

        [Test]
        public void should_return_existing_language_if_chapter_title_does_not_have_language()
        {
            _remoteWork.ParsedWorkInfo = GetParsedWorkInfo(new List<Language> { Language.Original }, _simpleReleaseTitle);

            Subject.Aggregate(_remoteWork).Languages.Should().Contain(_series.OriginalLanguage);
        }

        [Test]
        public void should_resolve_original_language_from_indexer_to_series_original_language()
        {
            _series.OriginalLanguage = Language.Korean;
            _remoteWork.Release.Languages = new List<Language> { Language.Original };
            _remoteWork.ParsedWorkInfo = GetParsedWorkInfo(new List<Language> { Language.Chinese }, "月刊ガンガンJOKER 2026年11月号 [雑誌]");

            Subject.Aggregate(_remoteWork).Languages.Should().Equal(Language.Korean);
        }

        [Test]
        public void should_return_parsed_language()
        {
            _remoteWork.ParsedWorkInfo = GetParsedWorkInfo(new List<Language> { Language.French }, _simpleReleaseTitle);

            Subject.Aggregate(_remoteWork).Languages.Should().Equal(_remoteWork.ParsedWorkInfo.Languages);
        }

        [TestCase("Series.Title.V01C01.MULTi.1080p.WEB.H265-RlsGroup")]
        [TestCase("Series Title (2025) [COMPLETA] [1080p H265 EAC3 MultiLang MultiSub][RlsGroup]")]
        [TestCase("Series Title - Volume 1 (2025) [COMPLETA] 720p H264 MULTILANG AAC 2.0 MULTISUB-RlsGroup")]
        [TestCase("Series Title (2007) V01C01 [Multilang AC3 Sub Spa Eng Rus]")]
        public void should_return_multi_languages_when_indexer_id_has_multi_languages_configuration(string releaseTitle)
        {
            var indexerDefinition = new IndexerDefinition
            {
                Id = 1,
                Settings = new TorrentRssIndexerSettings { MultiLanguages = new List<int> { Language.Original.Id, Language.French.Id } }
            };
            Mocker.GetMock<IIndexerFactory>()
                .Setup(v => v.Find(1))
                .Returns(indexerDefinition);

            _remoteWork.ParsedWorkInfo = GetParsedWorkInfo(new List<Language> { }, releaseTitle);
            _remoteWork.Release.IndexerId = 1;
            _remoteWork.Release.Title = releaseTitle;

            Subject.Aggregate(_remoteWork).Languages.Should().BeEquivalentTo(new List<Language> { _series.OriginalLanguage, Language.French });
            Mocker.GetMock<IIndexerFactory>().Verify(c => c.Find(1), Times.Once());
            Mocker.GetMock<IIndexerFactory>().VerifyNoOtherCalls();
        }

        [TestCase("Series.Title.V01C01.MULTi.1080p.WEB.H265-RlsGroup")]
        [TestCase("Series Title (2025) [COMPLETA] [1080p H265 EAC3 MultiLang MultiSub][RlsGroup]")]
        [TestCase("Series Title - Volume 1 (2025) [COMPLETA] 720p H264 MULTILANG AAC 2.0 MULTISUB-RlsGroup")]
        [TestCase("Series Title (2007) V01C01 [Multilang AC3 Sub Spa Eng Rus]")]
        public void should_return_multi_languages_from_indexer_with_id_when_indexer_id_and_name_are_set(string releaseTitle)
        {
            var indexerDefinition1 = new IndexerDefinition
            {
                Id = 1,
                Name = "MyIndexer1",
                Settings = new TorrentRssIndexerSettings { MultiLanguages = new List<int> { Language.Original.Id, Language.French.Id } }
            };
            var indexerDefinition2 = new IndexerDefinition
            {
                Id = 2,
                Name = "MyIndexer2",
                Settings = new TorrentRssIndexerSettings { MultiLanguages = new List<int> { Language.Original.Id, Language.German.Id } }
            };

            Mocker.GetMock<IIndexerFactory>()
                .Setup(v => v.Find(1))
                .Returns(indexerDefinition1);

            Mocker.GetMock<IIndexerFactory>()
                .Setup(v => v.All())
                .Returns(new List<IndexerDefinition>() { indexerDefinition1, indexerDefinition2 });

            _remoteWork.ParsedWorkInfo = GetParsedWorkInfo(new List<Language> { }, releaseTitle);
            _remoteWork.Release.IndexerId = 1;
            _remoteWork.Release.Indexer = "MyIndexer2";
            _remoteWork.Release.Title = releaseTitle;

            Subject.Aggregate(_remoteWork).Languages.Should().BeEquivalentTo(new List<Language> { _series.OriginalLanguage, Language.French });
            Mocker.GetMock<IIndexerFactory>().Verify(c => c.Find(1), Times.Once());
            Mocker.GetMock<IIndexerFactory>().VerifyNoOtherCalls();
        }

        [TestCase("Series.Title.V01C01.MULTi.1080p.WEB.H265-RlsGroup")]
        [TestCase("Series Title (2025) [COMPLETA] [1080p H265 EAC3 MultiLang MultiSub][RlsGroup]")]
        [TestCase("Series Title - Volume 1 (2025) [COMPLETA] 720p H264 MULTILANG AAC 2.0 MULTISUB-RlsGroup")]
        [TestCase("Series Title (2007) V01C01 [Multilang AC3 Sub Spa Eng Rus]")]
        public void should_return_multi_languages_when_indexer_name_has_multi_languages_configuration(string releaseTitle)
        {
            var indexerDefinition = new IndexerDefinition
            {
                Id = 1,
                Name = "MyIndexer (Prowlarr)",
                Settings = new TorrentRssIndexerSettings { MultiLanguages = new List<int> { Language.Original.Id, Language.French.Id } }
            };

            Mocker.GetMock<IIndexerFactory>()
                .Setup(v => v.FindByName("MyIndexer (Prowlarr)"))
                .Returns(indexerDefinition);

            _remoteWork.ParsedWorkInfo = GetParsedWorkInfo(new List<Language> { }, releaseTitle);
            _remoteWork.Release.Indexer = "MyIndexer (Prowlarr)";
            _remoteWork.Release.Title = releaseTitle;

            Subject.Aggregate(_remoteWork).Languages.Should().BeEquivalentTo(new List<Language> { _series.OriginalLanguage, Language.French });
            Mocker.GetMock<IIndexerFactory>().Verify(c => c.FindByName("MyIndexer (Prowlarr)"), Times.Once());
            Mocker.GetMock<IIndexerFactory>().VerifyNoOtherCalls();
        }

        [TestCase("Series.Title.V01C01.MULTi.1080p.WEB.H265-RlsGroup")]
        [TestCase("Series Title (2025) [COMPLETA] [1080p H265 EAC3 MultiLang MultiSub][RlsGroup]")]
        [TestCase("Series Title - Volume 1 (2025) [COMPLETA] 720p H264 MULTILANG AAC 2.0 MULTISUB-RlsGroup")]
        [TestCase("Series Title (2007) V01C01 [Multilang AC3 Sub Spa Eng Rus]")]
        public void should_return_multi_languages_when_release_as_unknown_as_default_language_and_indexer_has_multi_languages_configuration(string releaseTitle)
        {
            var indexerDefinition = new IndexerDefinition
            {
                Id = 1,
                Settings = new TorrentRssIndexerSettings { MultiLanguages = new List<int> { Language.Original.Id, Language.French.Id } }
            };
            Mocker.GetMock<IIndexerFactory>()
                .Setup(v => v.Find(1))
                .Returns(indexerDefinition);

            _remoteWork.ParsedWorkInfo = GetParsedWorkInfo(new List<Language> { Language.Unknown }, releaseTitle);
            _remoteWork.Release.IndexerId = 1;
            _remoteWork.Release.Title = releaseTitle;

            Subject.Aggregate(_remoteWork).Languages.Should().BeEquivalentTo(new List<Language> { _series.OriginalLanguage, Language.French });
            Mocker.GetMock<IIndexerFactory>().Verify(c => c.Find(1), Times.Once());
            Mocker.GetMock<IIndexerFactory>().VerifyNoOtherCalls();
        }

        [TestCase("Series.Title.V01C01.MULTi.1080p.WEB.H265-RlsGroup")]
        [TestCase("Series Title (2025) [COMPLETA] [1080p H265 EAC3 MultiLang MultiSub][RlsGroup]")]
        [TestCase("Series Title - Volume 1 (2025) [COMPLETA] 720p H264 MULTILANG AAC 2.0 MULTISUB-RlsGroup")]
        [TestCase("Series Title (2007) V01C01 [Multilang AC3 Sub Spa Eng Rus]")]
        public void should_return_multi_languages_when_release_as_specified_language_and_indexer_has_multi_languages_configuration(string releaseTitle)
        {
            var indexerDefinition = new IndexerDefinition
            {
                Id = 1,
                Settings = new TorrentRssIndexerSettings { MultiLanguages = new List<int> { Language.Original.Id, Language.French.Id } }
            };
            Mocker.GetMock<IIndexerFactory>()
                .Setup(v => v.Find(1))
                .Returns(indexerDefinition);

            _remoteWork.ParsedWorkInfo = GetParsedWorkInfo(new List<Language> { Language.French }, releaseTitle);
            _remoteWork.Release.IndexerId = 1;
            _remoteWork.Release.Title = releaseTitle;

            Subject.Aggregate(_remoteWork).Languages.Should().BeEquivalentTo(new List<Language> { _series.OriginalLanguage, Language.French });
            Mocker.GetMock<IIndexerFactory>().Verify(c => c.Find(1), Times.Once());
            Mocker.GetMock<IIndexerFactory>().VerifyNoOtherCalls();
        }

        [TestCase("Series.Title.V01C01.MULTi.1080p.WEB.H265-RlsGroup")]
        [TestCase("Series Title (2025) [COMPLETA] [1080p H265 EAC3 MultiLang MultiSub][RlsGroup]")]
        [TestCase("Series Title - Volume 1 (2025) [COMPLETA] 720p H264 MULTILANG AAC 2.0 MULTISUB-RlsGroup")]
        [TestCase("Series Title (2007) V01C01 [Multilang AC3 Sub Spa Eng Rus]")]
        public void should_return_multi_languages_when_release_as_other_language_and_indexer_has_multi_languages_configuration(string releaseTitle)
        {
            var indexerDefinition = new IndexerDefinition
            {
                Id = 1,
                Settings = new TorrentRssIndexerSettings { MultiLanguages = new List<int> { Language.Original.Id, Language.French.Id } }
            };
            Mocker.GetMock<IIndexerFactory>()
                .Setup(v => v.Find(1))
                .Returns(indexerDefinition);

            _remoteWork.ParsedWorkInfo = GetParsedWorkInfo(new List<Language> { Language.German }, releaseTitle);
            _remoteWork.Release.IndexerId = 1;
            _remoteWork.Release.Title = releaseTitle;

            Subject.Aggregate(_remoteWork).Languages.Should().BeEquivalentTo(new List<Language> { _series.OriginalLanguage, Language.French, Language.German });
            Mocker.GetMock<IIndexerFactory>().Verify(c => c.Find(1), Times.Once());
            Mocker.GetMock<IIndexerFactory>().VerifyNoOtherCalls();
        }

        [TestCase("Series.Title.V01C01.MULTi.1080p.WEB.H265-RlsGroup")]
        [TestCase("Series Title (2025) [COMPLETA] [1080p H265 EAC3 MultiLang MultiSub][RlsGroup]")]
        [TestCase("Series Title - Volume 1 (2025) [COMPLETA] 720p H264 MULTILANG AAC 2.0 MULTISUB-RlsGroup")]
        [TestCase("Series Title (2007) V01C01 [Multilang AC3 Sub Spa Eng Rus]")]
        public void should_return_original_when_indexer_has_no_multi_languages_configuration(string releaseTitle)
        {
            var indexerDefinition = new IndexerDefinition
            {
                Id = 1,
                Settings = new TorrentRssIndexerSettings { }
            };
            Mocker.GetMock<IIndexerFactory>()
                .Setup(v => v.Find(1))
                .Returns(indexerDefinition);

            _remoteWork.ParsedWorkInfo = GetParsedWorkInfo(new List<Language> { }, releaseTitle);
            _remoteWork.Release.IndexerId = 1;
            _remoteWork.Release.Title = releaseTitle;

            Subject.Aggregate(_remoteWork).Languages.Should().BeEquivalentTo(new List<Language> { _series.OriginalLanguage });
            Mocker.GetMock<IIndexerFactory>().Verify(c => c.Find(1), Times.Once());
            Mocker.GetMock<IIndexerFactory>().VerifyNoOtherCalls();
        }

        [TestCase("Series.Title.V01C01.MULTi.1080p.WEB.H265-RlsGroup")]
        [TestCase("Series Title (2025) [COMPLETA] [1080p H265 EAC3 MultiLang MultiSub][RlsGroup]")]
        [TestCase("Series Title - Volume 1 (2025) [COMPLETA] 720p H264 MULTILANG AAC 2.0 MULTISUB-RlsGroup")]
        [TestCase("Series Title (2007) V01C01 [Multilang AC3 Sub Spa Eng Rus]")]
        public void should_return_original_when_no_indexer_value(string releaseTitle)
        {
            _remoteWork.ParsedWorkInfo = GetParsedWorkInfo(new List<Language> { }, releaseTitle);
            _remoteWork.Release.Title = releaseTitle;

            Subject.Aggregate(_remoteWork).Languages.Should().BeEquivalentTo(new List<Language> { _series.OriginalLanguage });
            Mocker.GetMock<IIndexerFactory>().VerifyNoOtherCalls();
        }

        [Test]
        public void should_exclude_language_that_is_part_of_chapter_title_when_release_tokens_contains_chapter_title()
        {
            var releaseTitle = "Series.Title.V01C01.Jimmy.The.Greek.xyz-RlsGroup";
            var releaseTokens = ".Jimmy.The.Greek.xyz-RlsGroup";

            _remoteWork.Works.First().Title = "Jimmy The Greek";
            _remoteWork.ParsedWorkInfo = GetParsedWorkInfo(new List<Language> { Language.Greek }, releaseTitle, releaseTokens);

            Subject.Aggregate(_remoteWork).Languages.Should().Equal(_series.OriginalLanguage);
        }

        [Test]
        public void should_remove_parsed_language_that_is_part_of_chapter_title_when_release_tokens_contains_chapter_title()
        {
            var releaseTitle = "Series.Title.V01C01.Jimmy.The.Greek.French.xyz-RlsGroup";
            var releaseTokens = ".Jimmy.The.Greek.French.xyz-RlsGroup";

            _remoteWork.Works.First().Title = "Jimmy The Greek";
            _remoteWork.ParsedWorkInfo = GetParsedWorkInfo(new List<Language> { Language.Greek, Language.French }, releaseTitle, releaseTokens);

            Subject.Aggregate(_remoteWork).Languages.Should().Equal(Language.French);
        }

        [Test]
        public void should_not_exclude_language_that_is_part_of_chapter_title_when_release_tokens_does_not_contain_chapter_title()
        {
            var releaseTitle = "Series.Title.V01C01.xyz-RlsGroup";
            var releaseTokens = ".xyz-RlsGroup";

            _remoteWork.Works.First().Title = "Jimmy The Greek";
            _remoteWork.ParsedWorkInfo = GetParsedWorkInfo(new List<Language> { Language.Greek }, releaseTitle, releaseTokens);

            Subject.Aggregate(_remoteWork).Languages.Should().Equal(Language.Greek);
        }

        [Test]
        public void should_use_reparse_language_after_determining_languages_that_are_in_chapter_titles()
        {
            var releaseTitle = "Series.Title.V01C01.Jimmy.The.Greek.Greek.xyz-RlsGroup";
            var releaseTokens = ".Jimmy.The.Greek.Greek.xyz-RlsGroup";

            _remoteWork.Works.First().Title = "Jimmy The Greek";
            _remoteWork.ParsedWorkInfo = GetParsedWorkInfo(new List<Language> { Language.Greek }, releaseTitle, releaseTokens);

            Subject.Aggregate(_remoteWork).Languages.Should().Equal(Language.Greek);
        }

        [Test]
        public void should_return_multi_languages_from_indexer_with_name_when_indexer_id_does_not_exist()
        {
            var releaseTitle = "Series.Title.V01C01.MULTi.1080p.WEB.H265-RlsGroup";
            var indexerDefinition1 = new IndexerDefinition
            {
                Id = 1,
                Name = "MyIndexer1",
                Settings = new TorrentRssIndexerSettings { MultiLanguages = new List<int> { Language.Original.Id, Language.French.Id } }
            };
            var indexerDefinition2 = new IndexerDefinition
            {
                Id = 2,
                Name = "MyIndexer2",
                Settings = new TorrentRssIndexerSettings { MultiLanguages = new List<int> { Language.Original.Id, Language.German.Id } }
            };

            Mocker.GetMock<IIndexerFactory>()
                .Setup(v => v.Find(10))
                .Returns(null as IndexerDefinition);

            Mocker.GetMock<IIndexerFactory>()
                .Setup(v => v.FindByName("MyIndexer1"))
                .Returns(indexerDefinition1);

            Mocker.GetMock<IIndexerFactory>()
                .Setup(v => v.All())
                .Returns(new List<IndexerDefinition>() { indexerDefinition1, indexerDefinition2 });

            _remoteWork.ParsedWorkInfo = GetParsedWorkInfo(new List<Language> { }, releaseTitle);
            _remoteWork.Release.IndexerId = 10;
            _remoteWork.Release.Indexer = "MyIndexer1";
            _remoteWork.Release.Title = releaseTitle;

            Subject.Aggregate(_remoteWork).Languages.Should().BeEquivalentTo(new List<Language> { _series.OriginalLanguage, Language.French });
            Mocker.GetMock<IIndexerFactory>().Verify(c => c.Find(10), Times.Once());
            Mocker.GetMock<IIndexerFactory>().Verify(c => c.FindByName("MyIndexer1"), Times.Once());
            Mocker.GetMock<IIndexerFactory>().VerifyNoOtherCalls();
        }

        [Test]
        public void should_return_multi_languages_from_indexer_with_name_when_indexer_id_not_available()
        {
            var releaseTitle = "Series.Title.V01C01.MULTi.1080p.WEB.H265-RlsGroup";
            var indexerDefinition1 = new IndexerDefinition
            {
                Id = 1,
                Name = "MyIndexer1",
                Settings = new TorrentRssIndexerSettings { MultiLanguages = new List<int> { Language.Original.Id, Language.French.Id } }
            };
            var indexerDefinition2 = new IndexerDefinition
            {
                Id = 2,
                Name = "MyIndexer2",
                Settings = new TorrentRssIndexerSettings { MultiLanguages = new List<int> { Language.Original.Id, Language.German.Id } }
            };

            Mocker.GetMock<IIndexerFactory>()
                .Setup(v => v.Find(1))
                .Returns(null as IndexerDefinition);

            Mocker.GetMock<IIndexerFactory>()
                .Setup(v => v.FindByName("MyIndexer1"))
                .Returns(indexerDefinition1);

            Mocker.GetMock<IIndexerFactory>()
                .Setup(v => v.All())
                .Returns(new List<IndexerDefinition>() { indexerDefinition1, indexerDefinition2 });

            _remoteWork.ParsedWorkInfo = GetParsedWorkInfo(new List<Language> { }, releaseTitle);
            _remoteWork.Release.IndexerId = 0;
            _remoteWork.Release.Indexer = "MyIndexer1";
            _remoteWork.Release.Title = releaseTitle;

            Subject.Aggregate(_remoteWork).Languages.Should().BeEquivalentTo(new List<Language> { _series.OriginalLanguage, Language.French });
            Mocker.GetMock<IIndexerFactory>().Verify(c => c.Find(10), Times.Never());
            Mocker.GetMock<IIndexerFactory>().Verify(c => c.FindByName("MyIndexer1"), Times.Once());
            Mocker.GetMock<IIndexerFactory>().VerifyNoOtherCalls();
        }
    }
}
