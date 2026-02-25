using System;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class MultiVolumeSpecificationFixture : CoreTest<MultiVolumeSpecification>
    {
        private RemoteChapter _remoteChapter;

        [SetUp]
        public void Setup()
        {
            var series = Builder<Series>.CreateNew().With(s => s.Id = 1234).Build();
            _remoteChapter = new RemoteChapter
            {
                ParsedChapterInfo = new ParsedChapterInfo
                {
                    FullVolume = true,
                    VolumeNumbers = new[] { 1, 2, 3, 4, 5 }
                },
                Chapters = Builder<Chapter>.CreateListOfSize(3)
                                           .All()
                                           .With(s => s.SeriesId = series.Id)
                                           .BuildList(),
                Series = series,
                Release = new ReleaseInfo
                {
                    Title = "Series.Title.S01-05.720p.BluRay.X264-RlsGrp"
                }
            };
        }

        [Test]
        public void should_return_true_if_is_not_a_multi_volume_release()
        {
            _remoteChapter.ParsedChapterInfo.VolumeNumbers = new[] { 1 };
            _remoteChapter.Chapters.Last().ReleaseDateUtc = DateTime.UtcNow.AddDays(+2);
            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_is_a_multi_volume_release()
        {
            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeFalse();
        }
    }
}
