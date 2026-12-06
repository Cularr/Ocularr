using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.MediaFiles.ChapterImport.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Specifications
{
    [TestFixture]
    public class CloseSeriesMatchSpecificationFixture : CoreTest<CloseSeriesMatchSpecification>
    {
        private const string FilePath = "/downloads/A Series Title's Life v01.cbz";

        private LocalWork _localWork;
        private LocalSeriesGroup _match;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IImportSeriesMatchService>(Mocker.Resolve<ImportSeriesMatchService>());

            var series = new Series { Id = 1, Title = "A Series Title's Life" };
            var file = new LocalWorkEvidence { Path = FilePath, PageCount = 182, FileInfo = Parser.Parser.ParsePath("A Series Title's Life v01.cbz") };
            var candidate = new CandidateSeries(series)
            {
                MappedWorks = new Dictionary<string, List<Work>> { { FilePath, new List<Work> { new Work { VolumeNumber = 1, PageCount = 180 } } } }
            };

            _match = new LocalSeriesGroup("key", new List<LocalWorkEvidence> { file })
            {
                Candidate = candidate,
                Distance = new Distance(),
                Decision = IdentificationDecision.Automatic
            };

            _localWork = new LocalWork { Path = FilePath, Series = series };
        }

        private void GivenWorkDistances()
        {
            _match.WorkDistances = SeriesMatchReasons.WorkDistances(_match);
        }

        [Test]
        public void should_accept_without_series_match()
        {
            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_automatic_match_with_close_work()
        {
            GivenWorkDistances();
            _localWork.SeriesMatch = _match;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_file_far_from_its_work()
        {
            _match.Files[0].PageCount = 96;
            GivenWorkDistances();
            _localWork.SeriesMatch = _match;

            var decision = Subject.IsSatisfiedBy(_localWork, null);

            decision.Accepted.Should().BeFalse();
            decision.Reason.Should().Be(ImportRejectionReason.SeriesMatchNotClose);
            decision.Message.Should().Be("page count 96 vs 180");
        }

        [Test]
        public void should_reject_file_whose_tags_name_other_series()
        {
            _match.TagConflicts[FilePath] = "Tags say series Other Series, release is A Series Title's Life";

            _localWork.SeriesMatch = _match;

            var decision = Subject.IsSatisfiedBy(_localWork, null);

            decision.Reason.Should().Be(ImportRejectionReason.SeriesTagMismatch);
            decision.Message.Should().Be("Tags say series Other Series, release is A Series Title's Life");
        }

        [Test]
        public void should_reject_review_match_as_not_close()
        {
            _match.Decision = IdentificationDecision.NeedsReview;
            _match.Reasons = new List<string> { "no second agreeing fact" };
            _localWork.SeriesMatch = _match;

            var decision = Subject.IsSatisfiedBy(_localWork, null);

            decision.Reason.Should().Be(ImportRejectionReason.SeriesMatchNotClose);
            decision.Message.Should().Be("no second agreeing fact");
        }

        [Test]
        public void should_reject_ambiguous_review_match()
        {
            _match.Decision = IdentificationDecision.NeedsReview;
            _match.Ambiguous = true;
            _match.Reasons = new List<string> { "second series equally close: Other" };
            _localWork.SeriesMatch = _match;

            Subject.IsSatisfiedBy(_localWork, null).Reason.Should().Be(ImportRejectionReason.SeriesAmbiguous);
        }

        [Test]
        public void should_add_rejection_to_existing_decisions()
        {
            _match.Decision = IdentificationDecision.NeedsReview;
            _match.Reasons = new List<string> { "no second agreeing fact" };

            var decisions = Mocker.Resolve<IImportSeriesMatchService>().Apply(new List<ImportDecision> { new ImportDecision(_localWork) }, _match);

            decisions.Single().Rejections.Should().ContainSingle(r => r.Reason == ImportRejectionReason.SeriesMatchNotClose);
            decisions.Single().LocalWork.SeriesMatch.Should().BeSameAs(_match);
            decisions.Single().LocalWork.Evidence.Should().BeNull();
        }

        private void GivenSeries2016FileMatchedToSeries1940()
        {
            const string path = "/comics/.unsorted/Series Title (2016)/Series Title 002 (2016) (Digital).cbz";

            var series = new Series { Id = 2, Title = "Series Title", Year = 1940, OriginalLanguage = Language.English };
            var file = new LocalWorkEvidence { Path = path, Year = 2016, PageCount = 68, FileInfo = Parser.Parser.ParsePath("Series Title 002 (2016) (Digital).cbz") };

            _match = new LocalSeriesGroup("title:seriestitle", new List<LocalWorkEvidence> { file })
            {
                Candidate = new CandidateSeries(series)
                {
                    MappedWorks = new Dictionary<string, List<Work>> { { path, new List<Work> { new Work { Number = 2, PageCount = 68, ReleaseDate = "1940-07" } } } }
                },
                Distance = new Distance(),
                Decision = IdentificationDecision.Automatic
            };

            _localWork = new LocalWork { Path = path, Series = series, SeriesMatch = _match };
        }

        [Test]
        public void should_reject_issue_whose_cover_year_conflicts_with_mapped_work()
        {
            GivenSeries2016FileMatchedToSeries1940();
            GivenWorkDistances();

            var decision = Subject.IsSatisfiedBy(_localWork, null);

            decision.Reason.Should().Be(ImportRejectionReason.SeriesMatchNotClose);
            decision.Message.Should().Be("release year 2016 vs 1940");
        }

        [Test]
        public void should_reject_cover_year_conflict_of_named_series_match()
        {
            GivenSeries2016FileMatchedToSeries1940();

            Subject.IsSatisfiedBy(_localWork, null).Reason.Should().Be(ImportRejectionReason.SeriesMatchNotClose);
        }
    }
}
