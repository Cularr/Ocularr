using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]

    public class QualityAllowedByProfileSpecificationFixture : CoreTest<QualityAllowedByProfileSpecification>
    {
        private RemoteChapter _remoteChapter;

        public static object[] AllowedTestCases =
        {
            new object[] { Quality.RetailLQ },
            new object[] { Quality.ScanMQ },
            new object[] { Quality.HybridHQ }
        };

        public static object[] DeniedTestCases =
        {
            new object[] { Quality.ScanLQ },
            new object[] { Quality.RetailMQ },
            new object[] { Quality.HybridMQ }
        };

        [SetUp]
        public void Setup()
        {
            var fakeSeries = Builder<Series>.CreateNew()
                                            .With(c => c.QualityProfile = (LazyLoaded<QualityProfile>)new QualityProfile { Cutoff = Quality.HybridHQ.Id })
                                            .Build();

            _remoteChapter = new RemoteChapter
            {
                Series = fakeSeries,
                ParsedChapterInfo = new ParsedChapterInfo { Quality = new QualityModel(Quality.RetailLQ, new Revision(version: 2)) },
            };
        }

        [Test]
        [TestCaseSource(nameof(AllowedTestCases))]
        public void should_allow_if_quality_is_defined_in_profile(Quality qualityType)
        {
            _remoteChapter.ParsedChapterInfo.Quality.Quality = qualityType;
            _remoteChapter.Series.QualityProfile.Value.Items = Qualities.QualityFixture.GetDefaultQualities(Quality.RetailLQ, Quality.ScanMQ, Quality.HybridHQ);

            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeTrue();
        }

        [Test]
        [TestCaseSource(nameof(DeniedTestCases))]
        public void should_not_allow_if_quality_is_not_defined_in_profile(Quality qualityType)
        {
            _remoteChapter.ParsedChapterInfo.Quality.Quality = qualityType;
            _remoteChapter.Series.QualityProfile.Value.Items = Qualities.QualityFixture.GetDefaultQualities(Quality.RetailLQ, Quality.ScanMQ, Quality.HybridHQ);

            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeFalse();
        }
    }
}
