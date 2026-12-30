using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Profiles.Editions;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class RefreshSharedWorksFixture : DbTest<RefreshWorkService, Work>
    {
        private Series _series;
        private Series _magazine;
        private Guid _shared;
        private Guid _chapter;
        private Guid _issue;

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IEditionProfileService>()
                  .Setup(s => s.GetOrDefault(It.IsAny<int>()))
                  .Returns(new EditionProfile { Items = new List<EditionProfileItem> { new(EditionProfileItemType.Ordering, "hierarchical") } });

            Mocker.SetConstant<IWorkLinkRepository>(Mocker.Resolve<WorkLinkRepository>());
            Mocker.SetConstant<IWorkRepository>(Mocker.Resolve<WorkRepository>());
            Mocker.SetConstant<IWorkMergeRepository>(Mocker.Resolve<WorkMergeRepository>());
            Mocker.SetConstant<IWorkBindingRepository>(Mocker.Resolve<WorkBindingRepository>());
            Mocker.SetConstant<IWorkCollectionRepository>(Mocker.Resolve<WorkCollectionRepository>());
            Mocker.SetConstant<IWorkCollectionMemberRepository>(Mocker.Resolve<WorkCollectionMemberRepository>());
            Mocker.SetConstant<ISeriesRepository>(Mocker.Resolve<SeriesRepository>());
            Mocker.SetConstant<IWorkTitleService>(Mocker.Resolve<WorkTitleService>());

            _series = Builder<Series>.CreateNew()
                .With(s => s.Id = 0)
                .With(s => s.ForeignSeriesId = Guid.NewGuid())
                .With(s => s.TitleSlug = "series-title")
                .With(s => s.Path = "/comics/series-title")
                .With(s => s.Tags = new HashSet<int>())
                .With(s => s.SeriesType = SeriesType.Manga)
                .With(s => s.Language = Language.German)
                .With(s => s.OriginalLanguage = Language.Japanese)
                .With(s => s.MonitorNewItems = NewItemMonitorTypes.None)
                .With(s => s.SelectedCollectionId = null)
                .Build();

            _magazine = Builder<Series>.CreateNew()
                .With(s => s.Id = 0)
                .With(s => s.ForeignSeriesId = Guid.NewGuid())
                .With(s => s.TitleSlug = "weekly-series-title-magazine")
                .With(s => s.Path = "/comics/weekly-series-title-magazine")
                .With(s => s.Tags = new HashSet<int>())
                .With(s => s.SeriesType = SeriesType.Magazine)
                .With(s => s.Language = Language.Japanese)
                .With(s => s.OriginalLanguage = Language.Japanese)
                .With(s => s.AddOptions = new AddSeriesOptions { Monitor = MonitorTypes.None })
                .With(s => s.MonitorNewItems = NewItemMonitorTypes.None)
                .With(s => s.SelectedCollectionId = null)
                .Build();

            Db.Insert(_series);
            Db.Insert(_magazine);

            _shared = Guid.NewGuid();
            _chapter = Guid.NewGuid();
            _issue = Guid.NewGuid();
        }

        private static Work ForeignWork(Guid id, WorkKind kind, decimal? number)
        {
            return new Work { ForeignWorkId = id, Kind = kind, Number = number, Title = $"{kind} {number}" };
        }

        private SeriesInfo SeriesInfo(params Guid[] chapters)
        {
            return new SeriesInfo
            {
                Series = _series,
                Works = chapters.Select((id, i) => ForeignWork(id, WorkKind.Chapter, 823 + i)).ToList()
            };
        }

        private SeriesInfo MagazineInfo(bool withShared = true)
        {
            var info = new SeriesInfo
            {
                Series = _magazine,
                Works = new List<Work> { ForeignWork(_issue, WorkKind.Magazine, 20m) }
            };

            if (withShared)
            {
                info.Works.Add(ForeignWork(_shared, WorkKind.Chapter, 823m));
                info.Bindings = new List<ForeignWorkBinding> { new ForeignWorkBinding(_issue, _shared) };
            }

            return info;
        }

        private List<Work> SeriesWorks(int seriesId)
        {
            return Mocker.Resolve<IWorkRepository>().GetBySeriesId(seriesId);
        }

        [Test]
        public void should_store_a_work_sent_by_two_series_once_and_link_both()
        {
            Subject.RefreshWorks(_series, SeriesInfo(_shared, _chapter));
            Subject.RefreshWorks(_magazine, MagazineInfo());

            Db.All<Work>().Should().HaveCount(3);
            Db.All<WorkLink>().Should().HaveCount(4);

            var inSeries = SeriesWorks(_series.Id).Single(w => w.ForeignWorkId == _shared);
            var inMagazine = SeriesWorks(_magazine.Id).Single(w => w.ForeignWorkId == _shared);

            inMagazine.Id.Should().Be(inSeries.Id);
            inSeries.Monitored.Should().BeTrue();
            inMagazine.Monitored.Should().BeFalse();
        }

        [Test]
        public void should_report_newly_linked_shared_work_as_changed()
        {
            Subject.RefreshWorks(_series, SeriesInfo(_shared, _chapter));

            var changed = Subject.RefreshWorks(_magazine, MagazineInfo());

            changed.Select(w => w.ForeignWorkId).Should().Contain(_shared);
        }

        [Test]
        public void should_report_shared_work_unlinked_from_magazine_as_changed()
        {
            Subject.RefreshWorks(_series, SeriesInfo(_shared, _chapter));
            Subject.RefreshWorks(_magazine, MagazineInfo());

            var changed = Subject.RefreshWorks(_magazine, MagazineInfo(false));

            changed.Select(w => w.ForeignWorkId).Should().Contain(_shared);
        }

        [Test]
        public void should_bind_the_shared_work_in_the_magazine()
        {
            Subject.RefreshWorks(_series, SeriesInfo(_shared));
            Subject.RefreshWorks(_magazine, MagazineInfo());

            var shared = SeriesWorks(_series.Id).Single();

            Mocker.Resolve<IWorkBindingRepository>().GetBySeriesId(_magazine.Id)
                .Should().ContainSingle(b => b.ChildWorkId == shared.Id);
        }

        [Test]
        public void should_not_warn_when_a_magazine_links_old_works_of_another_series()
        {
            var info = SeriesInfo(_shared);
            info.Works.Single().ReleaseDateUtc = DateTime.UtcNow.AddYears(-1);

            _series.AddOptions = new AddSeriesOptions();
            Subject.RefreshWorks(_series, info);

            Subject.RefreshWorks(_magazine, MagazineInfo(false));

            var magazine = MagazineInfo();
            magazine.Works.Single(w => w.ForeignWorkId == _shared).ReleaseDateUtc = DateTime.UtcNow.AddYears(-1);

            Subject.RefreshWorks(_magazine, magazine);

            SeriesWorks(_magazine.Id).Should().HaveCount(2);
        }

        [Test]
        public void should_recalculate_series_that_shared_works_before_the_refresh()
        {
            Mocker.GetMock<IWorkFileStateService>()
                  .Setup(s => s.GetSharingSeriesIds(_magazine.Id))
                  .Returns(new List<int> { _series.Id, _magazine.Id });

            Subject.RefreshWorks(_magazine, MagazineInfo(false));

            Mocker.GetMock<IWorkFileStateService>()
                  .Verify(v => v.Recalculate(_magazine.Id, It.Is<IEnumerable<int>>(ids => ids.Contains(_series.Id))), Times.Once());
        }

        [Test]
        public void should_keep_a_shared_work_removed_from_one_series()
        {
            Subject.RefreshWorks(_series, SeriesInfo(_shared, _chapter));
            Subject.RefreshWorks(_magazine, MagazineInfo());

            Subject.RefreshWorks(_magazine, MagazineInfo(false));

            SeriesWorks(_magazine.Id).Select(w => w.ForeignWorkId).Should().Equal(_issue);
            SeriesWorks(_series.Id).Should().Contain(w => w.ForeignWorkId == _shared);
        }

        [Test]
        public void should_delete_a_shared_work_removed_from_every_series()
        {
            Subject.RefreshWorks(_series, SeriesInfo(_shared, _chapter));
            Subject.RefreshWorks(_magazine, MagazineInfo());

            Subject.RefreshWorks(_magazine, MagazineInfo(false));
            Subject.RefreshWorks(_series, SeriesInfo(_chapter));

            Db.All<Work>().Select(w => w.ForeignWorkId).Should().BeEquivalentTo(new[] { _chapter, _issue });
        }

        [Test]
        public void should_update_the_content_of_a_shared_work_for_every_series()
        {
            Subject.RefreshWorks(_series, SeriesInfo(_shared));
            Subject.RefreshWorks(_magazine, MagazineInfo());

            var info = MagazineInfo();
            var shared = info.Works.Single(w => w.ForeignWorkId == _shared);
            shared.Title = "Chapter Title";
            shared.MainTitle = "Chapter Title";
            Subject.RefreshWorks(_magazine, info);

            SeriesWorks(_series.Id).Single().Title.Should().Be("Chapter Title");
        }

        [Test]
        public void should_move_a_replaced_work_onto_an_existing_shared_work()
        {
            var old = Guid.NewGuid();

            Subject.RefreshWorks(_series, SeriesInfo(_shared));
            Subject.RefreshWorks(_magazine, new SeriesInfo { Series = _magazine, Works = new List<Work> { ForeignWork(old, WorkKind.Chapter, 823m) } });
            Db.Insert(new WorkFileWork { WorkFileId = 5, WorkId = SeriesWorks(_magazine.Id).Single().Id });

            var info = MagazineInfo();
            info.WorkReplacements = new List<WorkReplacement> { new WorkReplacement(old, _shared) };
            Subject.RefreshWorks(_magazine, info);

            Db.All<Work>().Select(w => w.ForeignWorkId).Should().BeEquivalentTo(new[] { _shared, _issue });
            SeriesWorks(_magazine.Id).Should().Contain(w => w.ForeignWorkId == _shared);
            Db.All<WorkFileWork>().Should().ContainSingle(l => l.WorkId == SeriesWorks(_series.Id).Single().Id);
        }

        [Test]
        public void should_report_replaced_work_moved_onto_shared_work_as_changed()
        {
            var old = Guid.NewGuid();

            Subject.RefreshWorks(_series, SeriesInfo(_shared));
            Subject.RefreshWorks(_magazine, new SeriesInfo { Series = _magazine, Works = new List<Work> { ForeignWork(old, WorkKind.Chapter, 823m), ForeignWork(_issue, WorkKind.Magazine, 20m) } });

            var info = MagazineInfo();
            info.WorkReplacements = new List<WorkReplacement> { new WorkReplacement(old, _shared) };
            var changed = Subject.RefreshWorks(_magazine, info);

            changed.Select(w => w.ForeignWorkId).Should().Contain(_shared);
        }

        [Test]
        public void should_merge_a_replaced_work_into_a_work_already_in_the_series()
        {
            var old = Guid.NewGuid();

            Subject.RefreshWorks(_series, SeriesInfo(_shared, old));
            Db.Insert(new WorkFileWork { WorkFileId = 5, WorkId = SeriesWorks(_series.Id).Single(w => w.ForeignWorkId == old).Id });

            var info = SeriesInfo(_shared);
            info.WorkReplacements = new List<WorkReplacement> { new WorkReplacement(old, _shared) };
            Subject.RefreshWorks(_series, info);

            var shared = SeriesWorks(_series.Id).Single();
            shared.ForeignWorkId.Should().Be(_shared);
            Db.All<WorkFileWork>().Should().ContainSingle(l => l.WorkId == shared.Id);
        }

        [Test]
        public void should_keep_the_owner_language_title_when_a_magazine_refreshes()
        {
            var info = SeriesInfo(_shared);
            info.Works.Single().Titles = new List<WorkTitle> { new() { Language = Language.Japanese, Title = "Japanese" }, new() { Language = Language.German, Title = "German" } };
            info.Works.Single().Title = "German";
            Subject.RefreshWorks(_series, info);

            var magazine = MagazineInfo();
            var shared = magazine.Works.Single(w => w.ForeignWorkId == _shared);
            shared.Titles = info.Works.Single().Titles;
            shared.Title = "Japanese";

            var changed = Subject.RefreshWorks(_magazine, magazine);
            Subject.RefreshWorks(_magazine, magazine);

            SeriesWorks(_magazine.Id).Single(w => w.ForeignWorkId == _shared).Title.Should().Be("German");
            changed.Should().Contain(w => w.ForeignWorkId == _shared);
            Subject.RefreshWorks(_magazine, magazine).Should().NotContain(w => w.ForeignWorkId == _shared);
        }

        [Test]
        public void should_report_work_with_new_titles_as_changed()
        {
            Subject.RefreshWorks(_series, SeriesInfo(_chapter));

            var info = SeriesInfo(_chapter);
            info.Works.Single().Titles = new List<WorkTitle> { new() { Language = Language.German, Title = "Kapitel" } };

            Subject.RefreshWorks(_series, info).Should().ContainSingle(w => w.ForeignWorkId == _chapter);

            info.Works.Single().Titles = new List<WorkTitle> { new() { Language = Language.German, Title = "Kapitel", AlsoIn = new List<Language> { Language.French } } };

            Subject.RefreshWorks(_series, info).Should().ContainSingle(w => w.ForeignWorkId == _chapter);
            Subject.RefreshWorks(_series, info).Should().BeEmpty();
        }

        [Test]
        public void should_pick_magazine_language_title_when_owner_drops_the_work()
        {
            var info = SeriesInfo(_shared, _chapter);
            info.Works.First().Titles = new List<WorkTitle> { new() { Language = Language.Japanese, Title = "Japanese" }, new() { Language = Language.German, Title = "German" } };
            info.Works.First().Title = "German";
            Subject.RefreshWorks(_series, info);

            var magazine = MagazineInfo();
            magazine.Works.Single(w => w.ForeignWorkId == _shared).Titles = info.Works.First().Titles;
            Subject.RefreshWorks(_magazine, magazine);

            Subject.RefreshWorks(_series, SeriesInfo(_chapter));

            SeriesWorks(_magazine.Id).Single(w => w.ForeignWorkId == _shared).Title.Should().Be("Japanese");
        }

        [Test]
        public void should_report_volume_whose_chapters_changed()
        {
            var volume = Guid.NewGuid();
            var info = SeriesInfo(_chapter);
            info.Works.Add(ForeignWork(volume, WorkKind.Volume, 81m));
            Subject.RefreshWorks(_series, info);

            var bound = SeriesInfo(_chapter);
            bound.Works.Add(ForeignWork(volume, WorkKind.Volume, 81m));
            bound.Bindings = new List<ForeignWorkBinding> { new(volume, _chapter) };

            Subject.RefreshWorks(_series, bound).Should().ContainSingle(w => w.ForeignWorkId == volume);
        }
    }
}
