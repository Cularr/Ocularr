using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators.Augmenters.Language;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Aggregation.Aggregators
{
    [TestFixture]
    public class AugmentLanguageFromWorkCollectionFixture : CoreTest<AugmentLanguageFromWorkCollection>
    {
        private LocalWork _localWork;
        private SeriesWorks _seriesWorks;

        [SetUp]
        public void Setup()
        {
            var work = new Work { Id = 10, Kind = WorkKind.Volume, Number = 1 };

            _seriesWorks = new SeriesWorks { Works = new List<Work> { work } };

            _localWork = new LocalWork
            {
                Series = new Series { Id = 1, OriginalLanguage = Language.Japanese },
                Works = new List<Work> { work }
            };

            Mocker.GetMock<IWorkService>().Setup(s => s.GetSeriesWorks(1)).Returns(_seriesWorks);
        }

        private void GivenCollection(int id, string language)
        {
            _seriesWorks.Collections.Add(new WorkCollection { Id = id, Language = language });
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = id, WorkId = 10 });
        }

        [Test]
        public void should_use_language_of_collection_holding_the_work()
        {
            GivenCollection(5, "de");

            Subject.AugmentLanguage(_localWork, null).Languages.Should().Equal(Language.German);
        }

        [Test]
        public void should_use_series_works_of_the_import()
        {
            GivenCollection(5, "de");
            _localWork.SeriesWorks = _seriesWorks;

            Subject.AugmentLanguage(_localWork, null).Languages.Should().Equal(Language.German);

            Mocker.GetMock<IWorkService>().Verify(s => s.GetSeriesWorks(It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_prefer_selected_collection()
        {
            GivenCollection(5, "de");
            GivenCollection(6, "fr");
            _localWork.Series.SelectedCollectionId = 6;

            Subject.AugmentLanguage(_localWork, null).Languages.Should().Equal(Language.French);
        }

        [Test]
        public void should_return_nothing_without_collection_language()
        {
            GivenCollection(5, null);

            Subject.AugmentLanguage(_localWork, null).Should().BeNull();
        }
    }
}
