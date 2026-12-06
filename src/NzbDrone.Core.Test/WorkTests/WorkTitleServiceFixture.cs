using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class WorkTitleServiceFixture : DbTest<WorkTitleService, Work>
    {
        private Series _series;
        private Series _magazine;
        private Work _work;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IWorkRepository>(Mocker.Resolve<WorkRepository>());
            Mocker.SetConstant<IWorkLinkRepository>(Mocker.Resolve<WorkLinkRepository>());
            Mocker.SetConstant<ISeriesRepository>(Mocker.Resolve<SeriesRepository>());

            _series = GivenSeries("series-title", SeriesType.Manga, Language.German);
            _magazine = GivenSeries("weekly-series-title-magazine", SeriesType.Magazine, Language.Japanese);

            _work = Db.Insert(new Work
            {
                SeriesId = _magazine.Id,
                ForeignWorkId = Guid.NewGuid(),
                Kind = WorkKind.Chapter,
                Title = "Japanese",
                MainTitle = "Plain",
                Titles = new List<WorkTitle> { new() { Language = Language.Japanese, Title = "Japanese" }, new() { Language = Language.German, Title = "German" } }
            });
        }

        private Series GivenSeries(string slug, SeriesType type, Language language)
        {
            var series = Builder<Series>.CreateNew()
                                        .With(s => s.Id = 0)
                                        .With(s => s.ForeignSeriesId = Guid.NewGuid())
                                        .With(s => s.TitleSlug = slug)
                                        .With(s => s.Path = "/comics/" + slug)
                                        .With(s => s.SeriesType = type)
                                        .With(s => s.Language = language)
                                        .With(s => s.OriginalLanguage = Language.Japanese)
                                        .With(s => s.Tags = new HashSet<int>())
                                        .Build();

            return Db.Insert(series);
        }

        [Test]
        public void should_pick_title_in_language_of_owner()
        {
            Mocker.Resolve<IWorkRepository>().InsertLinks(new[] { new Work { Id = _work.Id, SeriesId = _series.Id } });

            Subject.UpdateTitles(new[] { _work.Id }).Should().ContainSingle(w => w.Id == _work.Id);

            Db.All<Work>().Single().Title.Should().Be("German");
        }

        [Test]
        public void should_not_change_titles_already_in_language_of_owner()
        {
            Subject.UpdateTitles(new[] { _work.Id }).Should().BeEmpty();

            Db.All<Work>().Single().Title.Should().Be("Japanese");
        }

        [Test]
        public void should_find_owner_of_shared_work()
        {
            Mocker.Resolve<IWorkRepository>().InsertLinks(new[] { new Work { Id = _work.Id, SeriesId = _series.Id } });

            Subject.FindOwners(new[] { _work.Id })[_work.Id].Id.Should().Be(_series.Id);
        }
    }
}
