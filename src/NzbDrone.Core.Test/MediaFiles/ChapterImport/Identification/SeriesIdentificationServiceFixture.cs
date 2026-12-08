using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Identification
{
    [TestFixture]
    public class SeriesIdentificationServiceFixture : CoreTest<SeriesIdentificationService>
    {
        private Series _centaur;

        [SetUp]
        public void Setup()
        {
            _centaur = new Series
            {
                Id = 1,
                Title = "A Series Title's Life",
                Year = 2011,
                Publishers = new List<SeriesPublisher> { new SeriesPublisher { Name = "Seven Oasis" } },
                Creators = new List<Creator> { new Creator { Name = "Silk Lily" } }
            };
        }

        private static LocalWorkEvidence File(string name, int? pages = null)
        {
            return new LocalWorkEvidence { Path = "/unsorted/" + name, PageCount = pages, FileInfo = Parser.Parser.ParsePath(name), HasFileNameTitle = Parser.Parser.ParseTitle(name) != null };
        }

        private static LocalWorkEvidence Tagged(string name, string series, string publisher = null)
        {
            var file = File(name);
            file.SeriesTitle = series;
            file.SeriesTitleSource = "ComicInfo";
            file.Publisher = publisher;
            file.Sources = EvidenceSources.Tags;

            return file;
        }

        private CandidateSeries Candidate(Series series, LocalWorkEvidence file = null, int? storedPages = null)
        {
            var candidate = new CandidateSeries(series);

            if (file != null)
            {
                candidate.MappedWorks = new Dictionary<string, List<Work>> { { file.Path, new List<Work> { new Work { VolumeNumber = 1, PageCount = storedPages } } } };
            }

            return candidate;
        }

        private LocalSeriesGroup Decide(LocalWorkEvidence file, params CandidateSeries[] candidates)
        {
            var group = new LocalSeriesGroup("key", new List<LocalWorkEvidence> { file });
            Subject.Decide(group, candidates.ToList());

            return group;
        }

        [Test]
        public void should_log_one_short_line_per_case()
        {
            var target = new NLog.Targets.MemoryTarget { Layout = "${level}|${message}" };
            var factory = new NLog.LogFactory();
            var config = new NLog.Config.LoggingConfiguration(factory);
            config.AddRuleForAllLevels(target);
            factory.Configuration = config;
            Mocker.SetConstant(factory.GetLogger("identification"));

            var file = Tagged("A Series Title's Life 01.cbz", "A Series Title's Life", "Seven Oasis");
            file.Links.AddRange(Enumerable.Range(1, 6).Select(i => new ExternalLink { Url = $"https://example.org/series/{i}" }));

            Decide(file, Candidate(_centaur));

            var debug = target.Logs.Where(l => l.StartsWith("Debug|")).ToList();
            debug.Should().ContainSingle().Which.Should().Contain("A Series Title's Life").And.NotContain("\n");
            debug[0].Length.Should().BeLessThan(300);
            target.Logs.Should().NotContain(l => l.Contains("example.org/series"));
        }

        [Test]
        public void should_be_automatic_with_tag_title_and_publisher()
        {
            var group = Decide(Tagged("A Series Title's Life 01.cbz", "A Series Title's Life", "Seven Oasis"), Candidate(_centaur));

            group.Decision.Should().Be(IdentificationDecision.Automatic);
            group.Candidate.Series.Should().BeSameAs(_centaur);
        }

        [Test]
        public void should_be_automatic_with_file_name_and_page_count()
        {
            var file = File("A Series Title's Life v01 (Digital) (danke-Empire).cbz", 182);

            Decide(file, Candidate(_centaur, file, 180)).Decision.Should().Be(IdentificationDecision.Automatic);
        }

        [Test]
        public void should_review_bare_title_hit()
        {
            var group = Decide(File("A Series Title's Life v01 (Digital) (danke-Empire).cbz"), Candidate(_centaur));

            group.Decision.Should().Be(IdentificationDecision.NeedsReview);
            group.Candidate.Series.Should().BeSameAs(_centaur);
            group.Reasons.Should().Contain("no second agreeing fact");
        }

        [Test]
        public void should_review_page_count_mismatch_with_reason()
        {
            var file = File("A Series Title's Life v01 (Digital) (danke-Empire).cbz", 96);

            var group = Decide(file, Candidate(_centaur, file, 180));

            group.Decision.Should().Be(IdentificationDecision.NeedsReview);
            group.Reasons.First().Should().Be("page count 96 vs 180");
        }

        [Test]
        public void should_be_automatic_with_matching_id()
        {
            var file = File("A Series Title's Life 01.cbz");
            file.Links.Add(new ExternalLink { Name = "Metron", ExternalId = "7" });
            var candidate = Candidate(_centaur);
            candidate.Links.Add(new ExternalLink { Name = "Metron", ExternalId = "7" });

            Decide(file, candidate).Decision.Should().Be(IdentificationDecision.Automatic);
        }

        [Test]
        public void should_review_when_second_series_is_equally_close()
        {
            var other = new Series { Id = 2, Title = "A Series Title's Life", Publishers = _centaur.Publishers };

            var group = Decide(Tagged("A Series Title's Life 01.cbz", "A Series Title's Life", "Seven Oasis"), Candidate(_centaur), Candidate(other));

            group.Decision.Should().Be(IdentificationDecision.NeedsReview);
            group.Reasons.Should().Contain("second series equally close: A Series Title's Life");
        }

        [Test]
        public void should_never_be_automatic_for_excluded_series()
        {
            var candidate = Candidate(_centaur);
            candidate.Excluded = true;

            Decide(Tagged("A Series Title's Life 01.cbz", "A Series Title's Life", "Seven Oasis"), candidate).Decision.Should().Be(IdentificationDecision.NeedsReview);
        }

        [Test]
        public void should_be_unknown_for_distant_series()
        {
            Decide(Tagged("A Series Title's Life 01.cbz", "Other Series", "Carpet"), Candidate(_centaur)).Decision.Should().Be(IdentificationDecision.Unknown);
        }

        [Test]
        public void should_be_unknown_without_candidates()
        {
            var group = Decide(Tagged("A Series Title's Life 01.cbz", "Other Series"));

            group.Decision.Should().Be(IdentificationDecision.Unknown);
            group.Candidate.Should().BeNull();
        }

        [Test]
        public void should_review_when_tags_and_file_name_disagree()
        {
            var group = Decide(Tagged("Other Series v01.cbz", "A Series Title's Life", "Seven Oasis"), Candidate(_centaur));

            group.Decision.Should().Be(IdentificationDecision.NeedsReview);
            group.Reasons.Should().Contain("tags and file name name different series");
        }

        [Test]
        public void should_review_conflicting_series_start_year()
        {
            var file = Tagged("A Series Title's Life 01.cbz", "A Series Title's Life", "Seven Oasis");
            file.SeriesStartYear = 2020;

            var group = Decide(file, Candidate(_centaur));

            group.Decision.Should().Be(IdentificationDecision.NeedsReview);
            group.Reasons.Should().Contain("start year 2020 vs 2011");
        }

        [Test]
        public void should_not_take_folder_title_for_file_name_title()
        {
            var file = Tagged("001.cbz", "A Series Title's Life", "Seven Oasis");
            file.Path = "/unsorted/Misc/001.cbz";
            file.FileInfo = Parser.Parser.ParsePath(file.Path);
            file.HasFileNameTitle = false;

            Decide(file, Candidate(_centaur)).Reasons.Should().NotContain("tags and file name name different series");
        }

        [Test]
        public void should_keep_decisive_id_match_across_many_unscored_works()
        {
            var files = Enumerable.Range(1, 30).Select(n => File($"A Series Title's Life Ch.{n:000}.cbz")).ToList();
            files.ForEach(f => f.Links.Add(new ExternalLink { Name = "Metron", ExternalId = "7" }));
            var right = new CandidateSeries(_centaur) { Links = { new ExternalLink { Name = "Metron", ExternalId = "7" } } };
            var wrong = new CandidateSeries(new Series { Id = 2, Title = "A Series Title's Life", Year = 2011 }) { Links = { new ExternalLink { Name = "Metron", ExternalId = "8" } } };
            right.MappedWorks = files.ToDictionary(f => f.Path, _ => new List<Work> { new Work() });
            wrong.MappedWorks = right.MappedWorks;
            var group = new LocalSeriesGroup("key", files);

            Subject.Decide(group, new List<CandidateSeries> { wrong, right });

            group.Decision.Should().Be(IdentificationDecision.Automatic);
            group.Candidate.Should().BeSameAs(right);
        }

        [TestCase("Alternate Title v01.cbz")]
        [TestCase("v01.Ch.004.cbz")]
        [TestCase("Alternate Title (A Series Title's Life) v01.cbz")]
        public void should_not_flag_tags_matching_known_file_titles(string name)
        {
            var candidate = Candidate(_centaur);
            candidate.Titles.Add("Alternate Title");

            var group = Decide(Tagged(name, "A Series Title's Life", "Seven Oasis"), candidate);

            group.Reasons.Should().NotContain("tags and file name name different series");
        }

        [Test]
        public void should_identify_paths_against_library_candidates()
        {
            var file = Tagged("A Series Title's Life 01.cbz", "A Series Title's Life", "Seven Oasis");
            var group = new LocalSeriesGroup("key", new List<LocalWorkEvidence> { file });

            Mocker.GetMock<IEvidenceReader>().Setup(s => s.Read(It.IsAny<IEnumerable<string>>())).Returns(new List<LocalWorkEvidence> { file });
            Mocker.GetMock<IWorkGroupingService>().Setup(s => s.GroupFiles(It.IsAny<List<LocalWorkEvidence>>())).Returns(new List<LocalSeriesGroup> { group });
            Mocker.GetMock<ISeriesCandidateService>().Setup(s => s.GetLibraryCandidates(group, It.IsAny<IdentificationConfig>())).Returns(new List<CandidateSeries> { Candidate(_centaur) });

            var result = Subject.Identify(new List<string> { file.Path }, new IdentificationConfig());

            result.Should().ContainSingle().Which.Decision.Should().Be(IdentificationDecision.Automatic);
        }

        [Test]
        public void should_read_evidence_for_import_when_files_get_imported()
        {
            Mocker.GetMock<IWorkGroupingService>().Setup(s => s.GroupFiles(It.IsAny<List<LocalWorkEvidence>>())).Returns(new List<LocalSeriesGroup>());

            Subject.Identify(new List<string> { "/downloads/Series Title 001.pdf" }, new IdentificationConfig { ForImport = true });

            Mocker.GetMock<IEvidenceReader>().Verify(s => s.ReadForImport(It.IsAny<IEnumerable<string>>()), Times.Once());
            Mocker.GetMock<IEvidenceReader>().Verify(s => s.Read(It.IsAny<IEnumerable<string>>()), Times.Never());
        }

        [Test]
        public void should_accept_named_series_for_untagged_files()
        {
            var file = File("A Series Title's Life v01 (Digital).cbz");
            var group = Decide(file, Candidate(_centaur));
            Mocker.GetMock<ISeriesCandidateService>().Setup(s => s.GetCandidate(_centaur)).Returns(Candidate(_centaur));

            var match = Subject.MatchNamedSeries(new List<LocalSeriesGroup> { group }, _centaur);

            match.Candidate.Series.Should().BeSameAs(_centaur);
            match.Decision.Should().Be(IdentificationDecision.Automatic);
            match.TagConflicts.Should().BeEmpty();
        }

        [Test]
        public void should_not_be_automatic_when_cover_year_conflicts_with_mapped_work()
        {
            var seriestitle = new Series { Id = 2, Title = "Series Title", Year = 1940, FirstReleased = new DateTime(1940, 4, 24), LastReleased = new DateTime(2011, 10, 26) };
            var file = File("Series Title 002 (2016) (Digital).cbz", 68);
            file.Year = 2016;
            file.Number = "2";
            var candidate = new CandidateSeries(seriestitle)
            {
                MappedWorks = new Dictionary<string, List<Work>> { { file.Path, new List<Work> { new Work { Number = 2, PageCount = 68, ReleaseDate = "1940-07" } } } }
            };

            var group = Decide(file, candidate);

            group.Decision.Should().Be(IdentificationDecision.NeedsReview);
            group.Reasons.Should().Contain("release year 2016 vs 1940");
        }

        [Test]
        public void should_map_works_of_named_series_match()
        {
            var file = File("A Series Title's Life v01.cbz");
            var candidate = Candidate(_centaur);
            Mocker.GetMock<ISeriesCandidateService>().Setup(s => s.GetCandidate(_centaur)).Returns(candidate);

            Subject.MatchNamedSeries(new List<LocalSeriesGroup> { Decide(file, Candidate(_centaur)) }, _centaur);

            Mocker.GetMock<ISeriesCandidateService>().Verify(s => s.MapWorks(candidate, It.Is<IEnumerable<LocalWorkEvidence>>(f => f.Single() == file), null), Times.Once());
        }

        [Test]
        public void should_flag_files_whose_tags_contradict_named_series()
        {
            var tagged = Tagged("Other Series 001.cbz", "Other Series", "Carpet");
            var untagged = File("A Series Title's Life v01.cbz");
            var groups = new List<LocalSeriesGroup> { Decide(tagged, Candidate(_centaur)), Decide(untagged, Candidate(_centaur)) };
            Mocker.GetMock<ISeriesCandidateService>().Setup(s => s.GetCandidate(_centaur)).Returns(Candidate(_centaur));

            var match = Subject.MatchNamedSeries(groups, _centaur);

            match.Files.Should().HaveCount(2);
            match.TagConflicts.Should().ContainSingle().Which.Should().Be(new KeyValuePair<string, string>(tagged.Path, "ComicInfo series \"Other Series\" doesn't match \"A Series Title's Life\""));
        }

        [Test]
        public void should_report_conflicting_id_despite_matching_title()
        {
            var file = Tagged("A Series Title's Life 01.cbz", "A Series Title's Life");
            file.Links.Add(new ExternalLink { Name = "Metron", ExternalId = "2016" });
            file.Links.Add(new ExternalLink { Url = "https://example.org/issue/1" });
            var candidate = Candidate(_centaur);
            candidate.Links.Add(new ExternalLink { Name = "Metron", ExternalId = "2011" });

            Mocker.GetMock<ISeriesCandidateService>().Setup(s => s.GetCandidate(_centaur)).Returns(candidate);

            Subject.FindTagConflict(file, _centaur).Should().Be("Tag links (Metron 2016, https://example.org/issue/1) belong to another series than \"A Series Title's Life\"");
        }

        [TestCase("Other Series", "ComicInfo series \"Other Series\" doesn't match \"A Series Title's Life\"")]
        [TestCase("Alternate Title", null)]
        [TestCase(null, null)]
        public void should_report_tags_naming_other_series(string tagSeries, string expected)
        {
            var file = tagSeries == null ? File("A Series Title's Life 01.cbz") : Tagged("A Series Title's Life 01.cbz", tagSeries);
            var candidate = Candidate(_centaur);
            candidate.Titles.Add("Alternate Title");

            Mocker.GetMock<ISeriesCandidateService>().Setup(s => s.GetCandidate(_centaur)).Returns(candidate);

            Subject.FindTagConflict(file, _centaur).Should().Be(expected);
        }

        [TestCase(typeof(SeriesIdentificationService))]
        [TestCase(typeof(SeriesCandidateService))]
        public void should_not_depend_on_metadata_source(Type type)
        {
            var parameters = type.GetConstructors().SelectMany(c => c.GetParameters()).Select(p => p.ParameterType).ToList();

            parameters.Should().NotContain(new[] { typeof(ISearchForNewSeries), typeof(IProvideSeriesInfo), typeof(IExternalLinkResolver) });
        }
    }
}
