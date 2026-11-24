using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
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
        private const string FilePath = "/downloads/A Centaur's Life v01.cbz";

        private LocalWork _localWork;
        private LocalSeriesGroup _match;

        [SetUp]
        public void Setup()
        {
            var series = new Series { Id = 1, Title = "A Centaur's Life" };
            var file = new LocalWorkEvidence { Path = FilePath, PageCount = 182, FileInfo = Parser.Parser.ParsePath("A Centaur's Life v01.cbz") };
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
            _match.TagConflicts[FilePath] = "Tags say series Monstress, release is A Centaur's Life";

            _localWork.SeriesMatch = _match;

            var decision = Subject.IsSatisfiedBy(_localWork, null);

            decision.Reason.Should().Be(ImportRejectionReason.SeriesTagMismatch);
            decision.Message.Should().Be("Tags say series Monstress, release is A Centaur's Life");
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

            var decisions = CloseSeriesMatchSpecification.Apply(new List<ImportDecision> { new ImportDecision(_localWork) }, _match);

            decisions.Single().Rejections.Should().ContainSingle(r => r.Reason == ImportRejectionReason.SeriesMatchNotClose);
            decisions.Single().LocalWork.SeriesMatch.Should().BeSameAs(_match);
            decisions.Single().LocalWork.Evidence.Should().BeNull();
        }
    }
}
