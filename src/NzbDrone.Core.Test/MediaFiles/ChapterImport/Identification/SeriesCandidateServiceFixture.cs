using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.AlternativeTitles;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Identification
{
    [TestFixture]
    public class SeriesCandidateServiceFixture : CoreTest<SeriesCandidateService>
    {
        private Series _primarySeries;

        [SetUp]
        public void Setup()
        {
            _primarySeries = new Series { Id = 5, Title = "Series Title", Year = 2012, OriginalLanguage = Language.English };

            Mocker.GetMock<IAlternativeTitleService>()
                  .Setup(s => s.FindSeriesIdsByCleanTitles(It.IsAny<List<string>>()))
                  .Returns(new List<int>());

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(5))
                  .Returns(_primarySeries);

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindAllByTitle(It.IsAny<string>()))
                  .Returns(new List<Series>());

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindAllByTitle(It.IsAny<string>(), It.IsAny<int>()))
                  .Returns(new List<Series>());

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindAllByTitleInexact(It.IsAny<string>()))
                  .Returns(new List<Series>());

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetSeriesMatch(It.IsAny<string>()))
                  .Returns(new FindSeriesResult(null, SeriesMatchType.Unknown));
        }

        private static LocalSeriesGroup Group(params LocalWorkEvidence[] files)
        {
            return new LocalSeriesGroup("key", files.ToList());
        }

        private static LocalWorkEvidence File(string name, string tagSeries = null)
        {
            return new LocalWorkEvidence { Path = "/unsorted/" + name, SeriesTitle = tagSeries, FileInfo = Parser.Parser.ParsePath(name) };
        }

        [Test]
        public void should_only_use_override_series()
        {
            var candidates = Subject.GetLibraryCandidates(Group(File("Other Series 001.cbz", "Other Series")), new IdentificationConfig { OverrideSeries = _primarySeries });

            candidates.Should().ContainSingle().Which.Series.Should().BeSameAs(_primarySeries);
            Mocker.GetMock<ISeriesService>().Verify(s => s.FindAllByTitle(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_find_series_by_link()
        {
            var file = File("Series Title 001.cbz");
            file.Links.Add(new ExternalLink { Name = "Metron", ExternalId = "123" });

            Mocker.GetMock<ISeriesExternalLinkService>()
                  .Setup(s => s.FindSeriesByLink(file.Links[0]))
                  .Returns(_primarySeries);

            Subject.GetLibraryCandidates(Group(file), new IdentificationConfig()).Should().ContainSingle(c => c.Series == _primarySeries);
        }

        [Test]
        public void should_find_series_by_work_link()
        {
            var file = File("Series Title 001.cbz");
            file.Links.Add(new ExternalLink { Url = "https://comicvine.gamespot.com/seriestitle-1/4000-140529/" });

            Mocker.GetMock<IWorkExternalLinkService>()
                  .Setup(s => s.FindSeriesByLink(file.Links[0]))
                  .Returns(new List<Series> { _primarySeries });

            Subject.GetLibraryCandidates(Group(file), new IdentificationConfig()).Should().ContainSingle(c => c.Series == _primarySeries);
        }

        [Test]
        public void should_count_work_link_as_id_agreement()
        {
            var file = File("Series Title 001.cbz");
            file.Links.Add(new ExternalLink { Url = "https://comicvine.gamespot.com/seriestitle-1/4000-140529/" });

            Mocker.GetMock<IWorkExternalLinkService>()
                  .Setup(s => s.FindSeriesByLink(file.Links[0]))
                  .Returns(new List<Series> { _primarySeries });

            var candidate = Subject.GetLibraryCandidates(Group(file), new IdentificationConfig()).Single(c => c.Series == _primarySeries);

            SeriesDistanceCalculator.IdAgreement(file.Links, candidate).Should().BeTrue();
        }

        [Test]
        public void should_look_up_shared_link_once()
        {
            var files = Enumerable.Range(1, 3).Select(i => File($"Series Title {i:000}.cbz")).ToArray();
            files.ToList().ForEach(f => f.Links.Add(new ExternalLink { Name = "Metron", ExternalId = "123" }));

            Mocker.GetMock<ISeriesExternalLinkService>()
                  .Setup(s => s.FindSeriesByLink(It.IsAny<ExternalLink>()))
                  .Returns(_primarySeries);

            Subject.GetLibraryCandidates(Group(files), new IdentificationConfig());

            Mocker.GetMock<ISeriesExternalLinkService>().Verify(s => s.FindSeriesByLink(It.IsAny<ExternalLink>()), Times.Once());
        }

        [Test]
        public void should_find_series_by_tag_title()
        {
            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindAllByTitle("Series Title"))
                  .Returns(new List<Series> { _primarySeries });

            Subject.GetLibraryCandidates(Group(File("001.cbz", "Series Title")), new IdentificationConfig()).Should().ContainSingle(c => c.Series == _primarySeries);
        }

        [Test]
        public void should_find_series_by_alternative_title()
        {
            Mocker.GetMock<IAlternativeTitleService>()
                  .Setup(s => s.FindSeriesIdsByCleanTitles(It.Is<List<string>>(l => l.Contains("alternatetitle"))))
                  .Returns(new List<int> { 5 });

            Subject.GetLibraryCandidates(Group(File("001.cbz", "Alternate Title")), new IdentificationConfig()).Should().ContainSingle(c => c.Series == _primarySeries);
        }

        [Test]
        public void should_find_series_by_title_and_year()
        {
            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindAllByTitle("Series Title", 2012))
                  .Returns(new List<Series> { _primarySeries });

            Subject.GetLibraryCandidates(Group(File("Series Title (2012) 001.cbz")), new IdentificationConfig()).Should().ContainSingle(c => c.Series == _primarySeries);
        }

        [Test]
        public void should_score_every_series_of_ambiguous_title()
        {
            var series2011 = new Series { Id = 6, Title = "Series Title", Year = 2011 };
            var series2016 = new Series { Id = 7, Title = "Series Title", Year = 2016 };

            Mocker.GetMock<ISeriesService>().Setup(s => s.FindAllByTitle("Series Title")).Returns(new List<Series> { series2011, series2016 });
            Mocker.GetMock<ISeriesService>().Setup(s => s.FindAllByTitle("Series Title", 2016)).Returns(new List<Series> { series2016 });

            Subject.GetLibraryCandidates(Group(File("Series Title (2016) 001.cbz")), new IdentificationConfig())
                   .Select(c => c.Series.Id).Should().BeEquivalentTo(new[] { series2011.Id, series2016.Id });
        }

        [Test]
        public void should_map_each_candidate_from_original_parse()
        {
            var file = File("Series Title v01 Ch49.2.cbz", "Series Title");
            var expected = file.FileInfo.JsonClone();

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetWorks(It.IsAny<ParsedWorkInfo>(), It.IsAny<Series>(), It.IsAny<SeriesWorks>()))
                  .Callback<ParsedWorkInfo, Series, SeriesWorks>((info, _, _) =>
                  {
                      info.ChapterNumbers = [49.2m];
                      info.IsChapterPart = false;
                      info.ChapterPart = null;
                  })
                  .Returns(new List<Work>());

            Subject.MapWorks(new CandidateSeries(_primarySeries), new[] { file });

            file.FileInfo.Should().BeEquivalentTo(expected);
        }

        [Test]
        public void should_find_series_by_inexact_title()
        {
            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindAllByTitleInexact("Series Title Comic"))
                  .Returns(new List<Series> { _primarySeries });

            Subject.GetLibraryCandidates(Group(File("001.cbz", "Series Title Comic")), new IdentificationConfig()).Should().ContainSingle(c => c.Series == _primarySeries);
        }

        [Test]
        public void should_keep_name_matching_as_lowest_tier()
        {
            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetSeriesMatch("Series Title - Deluxe"))
                  .Returns(new FindSeriesResult(_primarySeries, SeriesMatchType.Title));

            Subject.GetLibraryCandidates(Group(File("x.cbz")), new IdentificationConfig { Names = new List<string> { "Series Title - Deluxe" } })
                   .Should().ContainSingle(c => c.Series == _primarySeries);
        }

        [Test]
        public void should_return_each_series_once()
        {
            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindAllByTitle("Series Title"))
                  .Returns(new List<Series> { _primarySeries });

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetSeriesMatch("Series Title"))
                  .Returns(new FindSeriesResult(_primarySeries, SeriesMatchType.Title));

            Subject.GetLibraryCandidates(Group(File("Series Title 001.cbz", "Series Title")), new IdentificationConfig { Names = new List<string> { "Series Title" } })
                   .Should().ContainSingle();
        }

        [Test]
        public void should_enrich_library_candidate()
        {
            var file = File("Series Title 001.cbz", "Series Title");
            var work = new Work { Id = 1, Number = 1 };

            Mocker.GetMock<ISeriesService>().Setup(s => s.FindAllByTitle("Series Title")).Returns(new List<Series> { _primarySeries });
            Mocker.GetMock<ISeriesExternalLinkService>().Setup(s => s.GetBySeriesId(5)).Returns(new List<ExternalLink> { new ExternalLink { Name = "Metron", ExternalId = "1" } });
            Mocker.GetMock<IAlternativeTitleService>().Setup(s => s.GetAllTitlesForSeries(5)).Returns(new List<AlternativeTitle> { new AlternativeTitle { Title = "Alternate Title" } });
            Mocker.GetMock<ISeriesTranslationService>().Setup(s => s.GetTranslations(5)).Returns(new List<SeriesTranslation> { new SeriesTranslation { Title = "Translated Title" } });
            Mocker.GetMock<IWorkCollectionRepository>().Setup(s => s.GetBySeriesId(5)).Returns(new List<WorkCollection> { new WorkCollection { Language = "fr" } });
            Mocker.GetMock<IParsingService>().Setup(s => s.GetWorks(It.IsAny<ParsedWorkInfo>(), _primarySeries, It.IsAny<SeriesWorks>())).Returns(new List<Work> { work });

            var candidate = Subject.GetLibraryCandidates(Group(file), new IdentificationConfig()).Single();

            candidate.Links.Should().ContainSingle(l => l.ExternalId == "1");
            candidate.Titles.Should().Contain(new[] { "Series Title", "Alternate Title", "Translated Title" });
            candidate.Languages.Should().Contain(new[] { Language.English, Language.French });
            candidate.MappedWorks[file.Path].Should().Equal(work);
        }

        [Test]
        public void should_score_every_series_sharing_inexact_title()
        {
            var amazing2014 = new Series { Id = 6, Title = "The Series Title", Year = 2014 };
            var amazing2018 = new Series { Id = 7, Title = "The Series Title", Year = 2018 };

            Mocker.GetMock<ISeriesService>().Setup(s => s.FindAllByTitleInexact("The Series Title (2014)")).Returns(new List<Series> { amazing2014, amazing2018 });

            Subject.GetLibraryCandidates(Group(File("001.cbz", "The Series Title (2014)")), new IdentificationConfig())
                   .Select(c => c.Series.Id).Should().BeEquivalentTo(new[] { amazing2014.Id, amazing2018.Id });
        }

        [TestCase("Series Title.cbz")]
        [TestCase("Series Title - Chapter Title.cbz")]
        public void should_map_works_from_tag_number_when_file_name_has_none(string name)
        {
            var file = File(name, "Series Title");
            file.Number = "1";
            ParsedWorkInfo mapped = null;

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetWorks(It.IsAny<ParsedWorkInfo>(), _primarySeries, It.IsAny<SeriesWorks>()))
                  .Callback<ParsedWorkInfo, Series, SeriesWorks>((info, _, _) => mapped = info)
                  .Returns(new List<Work>());

            Subject.MapWorks(new CandidateSeries(_primarySeries), new[] { file });

            mapped.GetTagNumbers().Should().Equal(1m);
        }

        [Test]
        public void should_map_works_in_tagged_language()
        {
            var file = File("Series Title v01.cbz", "Series Title");
            file.Language = "en";
            file.Sources = EvidenceSources.Tags;
            ParsedWorkInfo mapped = null;

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetWorks(It.IsAny<ParsedWorkInfo>(), _primarySeries, It.IsAny<SeriesWorks>()))
                  .Callback<ParsedWorkInfo, Series, SeriesWorks>((info, _, _) => mapped = info)
                  .Returns(new List<Work>());

            Subject.MapWorks(new CandidateSeries(_primarySeries), new[] { file });

            mapped.Languages.Should().Equal(Language.English);
        }

        [Test]
        public void should_not_map_files_without_parsed_info()
        {
            var file = new LocalWorkEvidence { Path = "/unsorted/x.cbz", SeriesTitle = "Series Title" };

            Mocker.GetMock<ISeriesService>().Setup(s => s.FindAllByTitle("Series Title")).Returns(new List<Series> { _primarySeries });

            Subject.GetLibraryCandidates(Group(file), new IdentificationConfig()).Single().MappedWorks.Should().NotContainKey(file.Path);
            Mocker.GetMock<IParsingService>().Verify(s => s.GetWorks(It.IsAny<ParsedWorkInfo>(), It.IsAny<Series>(), It.IsAny<SeriesWorks>()), Times.Never());
        }

        private ParsedWorkInfo MapWithOverride(LocalWorkEvidence file)
        {
            ParsedWorkInfo mapped = null;

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetWorks(It.IsAny<ParsedWorkInfo>(), _primarySeries, It.IsAny<SeriesWorks>()))
                  .Callback<ParsedWorkInfo, Series, SeriesWorks>((info, _, _) => mapped = info)
                  .Returns(new List<Work>());

            Subject.MapWorks(new CandidateSeries(_primarySeries), new[] { file });

            return mapped;
        }

        [Test]
        public void should_map_works_from_volume_of_consumer_over_file_name()
        {
            var file = File("Series Title v03.cbz", "Series Title");
            file.Volume = 12;
            file.Overrides = EvidenceOverrides.Volume;

            MapWithOverride(file).VolumeNumbers.Should().Equal(12);
        }

        [Test]
        public void should_map_works_from_number_of_consumer_over_file_name()
        {
            var file = File("Series Title 005.cbz", "Series Title");
            file.Number = "7";
            file.Overrides = EvidenceOverrides.Number;

            var mapped = MapWithOverride(file);

            mapped.ChapterNumbers.Should().Equal(7m);
            mapped.AbsoluteChapterNumbers.Should().BeEmpty();
        }

        [Test]
        public void should_map_works_of_unparsed_file_from_consumer_volume()
        {
            var file = new LocalWorkEvidence { Path = "/unsorted/scan_xyz.cbz", SeriesTitle = "Series Title", Volume = 10, Overrides = EvidenceOverrides.Volume };

            MapWithOverride(file).VolumeNumbers.Should().Equal(10);
        }

        [Test]
        public void should_map_consumer_volume_zero_as_volume_despite_tag_number()
        {
            var file = new LocalWorkEvidence { Path = "/unsorted/scan_xyz.cbz", SeriesTitle = "Series Title", Volume = 0, Number = "1", Overrides = EvidenceOverrides.Volume };

            var mapped = MapWithOverride(file);

            mapped.VolumeNumbers.Should().Equal(0);
            mapped.FullVolume.Should().BeTrue();
            mapped.AbsoluteChapterNumbers.Should().BeEmpty();
        }
    }
}
