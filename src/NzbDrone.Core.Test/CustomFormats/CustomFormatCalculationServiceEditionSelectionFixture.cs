using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.CustomFormats
{
    [TestFixture]
    public class CustomFormatCalculationServiceEditionSelectionFixture : CoreTest<CustomFormatCalculationService>
    {
        private Series _series;
        private SeriesWorks _seriesWorks;
        private CustomFormat _editionLanguage;
        private WorkCollection _german;
        private WorkCollection _japanese;
        private Work _chapter;

        [SetUp]
        public void Setup()
        {
            _seriesWorks = new SeriesWorks();
            _german = new WorkCollection { Id = 1, SeriesId = 4, Kind = WorkKind.Volume, Language = "de" };
            _japanese = new WorkCollection { Id = 2, SeriesId = 4, Kind = WorkKind.Volume, Language = "ja" };
            _seriesWorks.Collections.AddRange(new[] { _german, _japanese });
            _series = new Series { Id = 4, Title = "Series Title", SelectedCollectionId = _japanese.Id };
            _editionLanguage = new CustomFormat("Edition Language", new Core.CustomFormats.EditionLanguageSpecification());

            _chapter = GivenWork(11, WorkKind.Chapter);
            GivenWork(12, WorkKind.Volume, _german, _chapter);
            GivenWork(13, WorkKind.Volume, _japanese, _chapter);

            Mocker.GetMock<ICustomFormatService>().Setup(s => s.All()).Returns(new List<CustomFormat> { _editionLanguage });
            Mocker.GetMock<IWorkService>().Setup(s => s.GetSeriesWorks(4)).Returns(_seriesWorks);
            Mocker.SetConstant<IWorkEditionService>(Mocker.Resolve<WorkEditionService>());
        }

        private Work GivenWork(int id, WorkKind kind, WorkCollection edition = null, Work child = null)
        {
            var work = new Work { Id = id, SeriesId = 4, Kind = kind, Number = 1 };
            _seriesWorks.Works.Add(work);

            if (edition != null)
            {
                _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = edition.Id, WorkId = id });
            }

            if (child != null)
            {
                _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = id, ChildWorkId = child.Id });
            }

            return work;
        }

        private List<CustomFormat> Score(Work work, Language language)
        {
            var remoteWork = new RemoteWork
            {
                ParsedWorkInfo = Parser.Parser.ParseTitle("Series Title v01 (Digital) (Group)"),
                Series = _series,
                Works = new List<Work> { work },
                Languages = new List<Language> { language }
            };

            return Subject.ParseCustomFormat(remoteWork, 0);
        }

        [Test]
        public void should_take_language_of_hidden_volume()
        {
            Score(_seriesWorks.Works.Find(w => w.Id == 12), Language.German).Should().Contain(_editionLanguage);
        }

        [Test]
        public void should_take_language_of_selected_edition_for_shared_chapter()
        {
            Score(_chapter, Language.Japanese).Should().Contain(_editionLanguage);
        }

        [Test]
        public void should_take_language_of_selected_volume_for_chapter_in_chapter_edition()
        {
            var chapters = new WorkCollection { Id = 3, SeriesId = 4, Kind = WorkKind.Chapter };
            _seriesWorks.Collections.Add(chapters);
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = chapters.Id, WorkId = _chapter.Id });

            Score(_chapter, Language.Japanese).Should().Contain(_editionLanguage);
        }

        [Test]
        public void should_not_match_chapter_without_edition_language()
        {
            var chapters = new WorkCollection { Id = 3, SeriesId = 4, Kind = WorkKind.Chapter };
            _seriesWorks.Collections.Add(chapters);

            Score(GivenWork(21, WorkKind.Chapter, chapters), Language.Japanese).Should().NotContain(_editionLanguage);
        }
    }
}
