using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.AlternativeTitles;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ComicTests
{
    [TestFixture]
    public class AlternativeTitleServiceFixture : DbTest<AlternativeTitleService, AlternativeTitle>
    {
        private Series _series;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IAlternativeTitleRepository>(Mocker.Resolve<AlternativeTitleRepository>());

            _series = new Series { Id = 1, Title = "One Piece", CleanTitle = "onepiece" };
        }

        private static AlternativeTitle Title(string title, Language language = null)
        {
            return new AlternativeTitle(title, AlternativeTitleType.Translation, language ?? Language.English);
        }

        [Test]
        public void should_insert_new_titles()
        {
            Subject.UpdateTitles(new List<AlternativeTitle> { Title("Pirate Story"), Title("Piraten", Language.German) }, _series);

            AllStoredModels.Should().HaveCount(2);
            AllStoredModels.Should().OnlyContain(t => t.SeriesId == _series.Id);
        }

        [Test]
        public void should_store_series_title_once_and_skip_duplicates()
        {
            Subject.UpdateTitles(new List<AlternativeTitle> { Title("One Piece"), Title("Pirate Story"), Title("Pirate-Story") }, _series);

            AllStoredModels.Select(t => t.Title).Should().BeEquivalentTo(new[] { "One Piece", "Pirate Story" });
        }

        [Test]
        public void should_keep_shared_titles_for_both_series()
        {
            Subject.UpdateTitles(new List<AlternativeTitle> { Title("Shared Title") }, new Series { Id = 2, Title = "Other", CleanTitle = "other" });

            Subject.UpdateTitles(new List<AlternativeTitle> { Title("Shared Title") }, _series);

            Subject.FindSeriesIdsByCleanTitles(new List<string> { "sharedtitle" }).Should().BeEquivalentTo(new[] { 2, _series.Id });
        }

        [Test]
        public void should_update_changed_and_delete_removed_titles()
        {
            Subject.UpdateTitles(new List<AlternativeTitle> { Title("Pirate Story"), Title("Gone") }, _series);
            var id = AllStoredModels.Single(t => t.Title == "Pirate Story").Id;

            Subject.UpdateTitles(new List<AlternativeTitle> { Title("Pirate Story", Language.German) }, _series);

            AllStoredModels.Should().ContainSingle();
            AllStoredModels.Single().Id.Should().Be(id);
            AllStoredModels.Single().Language.Should().Be(Language.German);
        }

        [Test]
        public void should_find_series_by_clean_title()
        {
            Subject.UpdateTitles(new List<AlternativeTitle> { Title("Pirate Story") }, _series);

            Subject.FindSeriesIdsByCleanTitles(new List<string> { "piratestory" }).Should().Equal(_series.Id);
        }

        [Test]
        public void should_delete_titles_when_series_deleted()
        {
            Subject.UpdateTitles(new List<AlternativeTitle> { Title("Pirate Story") }, _series);

            Subject.HandleAsync(new SeriesDeletedEvent(new List<Series> { _series }, false, false));

            AllStoredModels.Should().BeEmpty();
        }
    }
}
