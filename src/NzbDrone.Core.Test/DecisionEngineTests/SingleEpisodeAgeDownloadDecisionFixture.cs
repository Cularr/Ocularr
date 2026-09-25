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
    public class SingleChapterAgeDownloadDecisionFixture : CoreTest<VolumePackOnlySpecification>
    {
        private RemoteChapter _parseResultMulti;
        private RemoteChapter _parseResultSingle;
        private Series _series;
        private List<Chapter> _chapters;
        private VolumeSearchCriteria _multiSearch;
        private ReleaseDecisionInformation _multiInfo;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                                    .With(s => s.Volumes = Builder<Volume>.CreateListOfSize(1).Build().ToList())
                                    .With(s => s.SeriesType = SeriesTypes.Standard)
                                    .Build();

            _chapters = new List<Chapter>();
            _chapters.Add(CreateChapterStub(1, 400));
            _chapters.Add(CreateChapterStub(2, 370));
            _chapters.Add(CreateChapterStub(3, 340));
            _chapters.Add(CreateChapterStub(4, 310));

            _multiSearch = new VolumeSearchCriteria();
            _multiSearch.Chapters = _chapters.ToList();
            _multiSearch.VolumeNumber = 1;
            _multiInfo = new ReleaseDecisionInformation(false, _multiSearch);

            _parseResultMulti = new RemoteChapter
            {
                Series = _series,
                Release = new ReleaseInfo(),
                ParsedChapterInfo = new ParsedChapterInfo { Quality = new QualityModel(Quality.SDTV, new Revision(version: 2)), FullVolume = true },
                Chapters = _chapters.ToList()
            };

            _parseResultSingle = new RemoteChapter
            {
                Series = _series,
                Release = new ReleaseInfo(),
                ParsedChapterInfo = new ParsedChapterInfo { Quality = new QualityModel(Quality.SDTV, new Revision(version: 2)) },
                Chapters = new List<Chapter>()
            };
        }

        private Chapter CreateChapterStub(int number, int age)
        {
            return new Chapter()
                   {
                        VolumeNumber = 1,
                        ChapterNumber = number,
                        ReleaseDateUtc = DateTime.UtcNow.AddDays(-age)
                   };
        }

        [TestCase(1, 200, false)]
        [TestCase(4, 200, false)]
        [TestCase(1, 600, true)]
        [TestCase(1, 365, true)]
        [TestCase(4, 365, true)]
        [TestCase(1, 0, true)]
        public void single_chapter_release(int chapter, int volumeSearchMaximumSingleChapterAge, bool expectedResult)
        {
            _parseResultSingle.Release.VolumeSearchMaximumSingleChapterAge = volumeSearchMaximumSingleChapterAge;
            _parseResultSingle.Chapters.Clear();
            _parseResultSingle.Chapters.Add(_chapters.Find(e => e.ChapterNumber == chapter));

            Subject.IsSatisfiedBy(_parseResultSingle, _multiInfo).Accepted.Should().Be(expectedResult);
        }

        // should always accept all volume packs
        [TestCase(200, true)]
        [TestCase(600, true)]
        [TestCase(365, true)]
        [TestCase(0, true)]
        public void multi_chapter_release(int volumeSearchMaximumSingleChapterAge, bool expectedResult)
        {
            _parseResultMulti.Release.VolumeSearchMaximumSingleChapterAge = volumeSearchMaximumSingleChapterAge;

            Subject.IsSatisfiedBy(_parseResultMulti, _multiInfo).Accepted.Should().BeTrue();
        }
    }
}
