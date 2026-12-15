using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class WorkEditionServiceFixture : CoreTest<WorkEditionService>
    {
        private Series _series;
        private SeriesWorks _seriesWorks;
        private WorkCollection _chapters;
        private WorkCollection _english;

        [SetUp]
        public void Setup()
        {
            _seriesWorks = new SeriesWorks();
            _chapters = new WorkCollection { Id = 1, SeriesId = 4, Kind = WorkKind.Chapter };
            _english = new WorkCollection { Id = 2, SeriesId = 4, Kind = WorkKind.Volume, Language = "en" };
            _seriesWorks.Collections.AddRange(new[] { _chapters, _english });
            _series = new Series { Id = 4, SelectedCollectionId = _english.Id };

            Mocker.GetMock<IWorkService>().Setup(s => s.GetSeriesWorks(4)).Returns(_seriesWorks);
        }

        private void GivenWork(int id, WorkKind kind, WorkCollection edition, int? childId = null)
        {
            _seriesWorks.Works.Add(new Work { Id = id, SeriesId = 4, Kind = kind, Number = id });
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = edition.Id, WorkId = id });

            if (childId.HasValue)
            {
                _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = id, ChildWorkId = childId.Value });
            }
        }

        [Test]
        public void should_take_language_of_volume_for_chapter_in_chapter_edition()
        {
            GivenWork(11, WorkKind.Chapter, _chapters);
            GivenWork(21, WorkKind.Volume, _english, 11);

            Subject.GetEditionLanguage(_series, new[] { 11 }).Should().Be(Language.English);
            Subject.GetEdition(_series, new[] { 11 }).Should().Be(_chapters);
        }

        [Test]
        public void should_take_language_of_own_edition_for_volume()
        {
            GivenWork(21, WorkKind.Volume, _english);

            Subject.GetEditionLanguage(_series, new[] { 21 }).Should().Be(Language.English);
        }

        [TestCase("English")]
        [TestCase("German")]
        public void should_use_series_language_when_chapter_edition_is_selected(string language)
        {
            _chapters.Id = 3;
            var german = new WorkCollection { Id = 1, SeriesId = 4, Kind = WorkKind.Volume, Language = "de" };
            _seriesWorks.Collections.Add(german);
            _series.SelectedCollectionId = _chapters.Id;
            _series.Language = (Language)language;
            GivenWork(11, WorkKind.Chapter, _chapters);
            GivenWork(21, WorkKind.Volume, german, 11);
            GivenWork(22, WorkKind.Volume, _english, 11);

            Subject.GetEditionLanguage(_series, new[] { 11 }).Should().Be(_series.Language);
        }

        [Test]
        public void should_return_null_for_chapter_without_language_in_any_edition()
        {
            GivenWork(11, WorkKind.Chapter, _chapters);

            Subject.GetEditionLanguage(_series, new[] { 11 }).Should().BeNull();
        }

        [Test]
        public void should_return_null_without_works()
        {
            Subject.GetEditionLanguage(_series, new int[0]).Should().BeNull();
        }

        [Test]
        public void should_not_fall_back_to_series_language_without_works()
        {
            _series.Language = Language.English;

            Subject.GetEditionLanguage(_series, new int[0]).Should().BeNull();
        }
    }
}
