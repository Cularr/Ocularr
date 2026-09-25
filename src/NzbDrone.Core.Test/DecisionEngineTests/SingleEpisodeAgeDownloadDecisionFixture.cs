using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class SingleEpisodeAgeDownloadDecisionFixture : CoreTest<VolumePackOnlySpecification>
    {
        private RemoteEpisode _parseResultMulti;
        private RemoteEpisode _parseResultSingle;
        private Series _series;
        private List<Episode> _episodes;
        private VolumeSearchCriteria _multiSearch;
        private ReleaseDecisionInformation _multiInfo;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                                    .With(s => s.Volumes = Builder<Volume>.CreateListOfSize(1).Build().ToList())
                                    .With(s => s.SeriesType = SeriesTypes.Standard)
                                    .Build();

            _episodes = new List<Episode>();
            _episodes.Add(CreateEpisodeStub(1, 400));
            _episodes.Add(CreateEpisodeStub(2, 370));
            _episodes.Add(CreateEpisodeStub(3, 340));
            _episodes.Add(CreateEpisodeStub(4, 310));

            _multiSearch = new VolumeSearchCriteria();
            _multiSearch.Episodes = _episodes.ToList();
            _multiSearch.VolumeNumber = 1;
            _multiInfo = new ReleaseDecisionInformation(false, _multiSearch);

            _parseResultMulti = new RemoteEpisode
            {
                Series = _series,
                Release = new ReleaseInfo(),
                ParsedEpisodeInfo = new ParsedEpisodeInfo { Quality = new QualityModel(Quality.SDTV, new Revision(version: 2)), FullVolume = true },
                Episodes = _episodes.ToList()
            };

            _parseResultSingle = new RemoteEpisode
            {
                Series = _series,
                Release = new ReleaseInfo(),
                ParsedEpisodeInfo = new ParsedEpisodeInfo { Quality = new QualityModel(Quality.SDTV, new Revision(version: 2)) },
                Episodes = new List<Episode>()
            };
        }

        private Episode CreateEpisodeStub(int number, int age)
        {
            return new Episode()
                   {
                        VolumeNumber = 1,
                        EpisodeNumber = number,
                        ReleaseDateUtc = DateTime.UtcNow.AddDays(-age)
                   };
        }

        [TestCase(1, 200, false)]
        [TestCase(4, 200, false)]
        [TestCase(1, 600, true)]
        [TestCase(1, 365, true)]
        [TestCase(4, 365, true)]
        [TestCase(1, 0, true)]
        public void single_episode_release(int episode, int volumeSearchMaximumSingleEpisodeAge, bool expectedResult)
        {
            _parseResultSingle.Release.VolumeSearchMaximumSingleEpisodeAge = volumeSearchMaximumSingleEpisodeAge;
            _parseResultSingle.Episodes.Clear();
            _parseResultSingle.Episodes.Add(_episodes.Find(e => e.EpisodeNumber == episode));

            Subject.IsSatisfiedBy(_parseResultSingle, _multiInfo).Accepted.Should().Be(expectedResult);
        }

        // should always accept all volume packs
        [TestCase(200, true)]
        [TestCase(600, true)]
        [TestCase(365, true)]
        [TestCase(0, true)]
        public void multi_episode_release(int volumeSearchMaximumSingleEpisodeAge, bool expectedResult)
        {
            _parseResultMulti.Release.VolumeSearchMaximumSingleEpisodeAge = volumeSearchMaximumSingleEpisodeAge;

            Subject.IsSatisfiedBy(_parseResultMulti, _multiInfo).Accepted.Should().BeTrue();
        }
    }
}
