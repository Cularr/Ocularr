using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.ParserTests.ParsingServiceTests
{
    [TestFixture]
    public class GetWorksFixture : CoreTest<ParsingService>
    {
        private Series _series;
        private SeriesWorks _seriesWorks;
        private WorkCollection _jaVolumes;
        private WorkCollection _enVolumes;
        private WorkCollection _jaChapters;
        private WorkCollection _enChapters;
        private int _nextId;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 1, Title = "Series" };
            _seriesWorks = new SeriesWorks();
            _nextId = 0;

            _jaVolumes = GivenCollection(WorkKind.Volume, "ja");
            _enVolumes = GivenCollection(WorkKind.Volume, "en");
            _jaChapters = GivenCollection(WorkKind.Chapter, "ja");
            _enChapters = GivenCollection(WorkKind.Chapter, "en");

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(_series.Id))
                  .Returns(_seriesWorks);
        }

        private WorkCollection GivenCollection(WorkKind kind, string language)
        {
            var collection = new WorkCollection { Id = ++_nextId, SeriesId = 1, Kind = kind, Language = language, ForeignCollectionId = Guid.NewGuid() };
            _seriesWorks.Collections.Add(collection);

            return collection;
        }

        private Work GivenWork(WorkCollection collection, decimal number, WorkCountType countType = WorkCountType.Main)
        {
            var work = new Work { Id = ++_nextId, SeriesId = 1, Kind = collection.Kind, Number = number, CountType = countType };
            _seriesWorks.Works.Add(work);
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = collection.Id, WorkId = work.Id });

            return work;
        }

        private static ParsedWorkInfo Chapters(params decimal[] numbers)
        {
            return new ParsedWorkInfo { SeriesTitle = "Series", ChapterNumbers = numbers, Languages = new List<Language> { Language.Unknown } };
        }

        private static ParsedWorkInfo Volume(int number, Language language)
        {
            return new ParsedWorkInfo { SeriesTitle = "Series", VolumeNumber = number, FullVolume = true, Languages = new List<Language> { language } };
        }

        [Test]
        public void should_match_decimal_chapter()
        {
            GivenWork(_jaChapters, 7m);
            var chapter = GivenWork(_jaChapters, 7.5m);

            Subject.GetWorks(Chapters(7.5m), _series).Should().Equal(chapter);
        }

        [Test]
        public void should_include_decimal_main_chapters_but_not_extras_in_range()
        {
            var works = Enumerable.Range(1, 3).Select(n => GivenWork(_jaChapters, n)).ToList();
            var decimalChapter = GivenWork(_jaChapters, 2.5m);
            GivenWork(_jaChapters, 2.6m, WorkCountType.Extra);
            GivenWork(_jaChapters, 4m);

            Subject.GetWorks(Chapters(1, 2, 3), _series).Should().Equal(works[0], works[1], decimalChapter, works[2]);
        }

        [Test]
        public void should_prefer_chapter_in_release_language()
        {
            GivenWork(_jaChapters, 5m);
            var english = GivenWork(_enChapters, 5m);

            var info = Chapters(5m);
            info.Languages = new List<Language> { Language.English };

            Subject.GetWorks(info, _series).Should().Equal(english);
        }

        [Test]
        public void should_prefer_selected_collection_without_language()
        {
            GivenWork(_jaVolumes, 3m);
            var english = GivenWork(_enVolumes, 3m);
            _series.SelectedCollectionId = _enVolumes.Id;

            Subject.GetWorks(Volume(3, Language.Unknown), _series).Should().Equal(english);
        }

        [Test]
        public void should_prefer_release_language_over_selected_collection()
        {
            var japanese = GivenWork(_jaVolumes, 3m);
            GivenWork(_enVolumes, 3m);
            _series.SelectedCollectionId = _enVolumes.Id;

            Subject.GetWorks(Volume(3, Language.Japanese), _series).Should().Equal(japanese);
        }

        [Test]
        public void should_prefer_chapter_over_volume_when_both_parsed()
        {
            GivenWork(_jaVolumes, 3m);
            var chapter = GivenWork(_jaChapters, 17m);

            var info = Chapters(17m);
            info.VolumeNumber = 3;

            Subject.GetWorks(info, _series).Should().Equal(chapter);
        }

        [Test]
        public void should_not_match_volume_release_without_volume_works()
        {
            GivenWork(_jaChapters, 1m);

            Subject.GetWorks(Volume(1, Language.Japanese), _series).Should().BeEmpty();
        }
    }
}
