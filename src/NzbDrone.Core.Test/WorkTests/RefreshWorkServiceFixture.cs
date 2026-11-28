using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class RefreshWorkServiceFixture : DbTest<RefreshWorkService, Work>
    {
        private Series _series;
        private Guid _volume1;
        private Guid _chapter1;
        private Guid _chapter2;
        private Guid _volumeCollection;
        private Guid _chapterCollection;
        private Guid _jaEdition;
        private Guid _enEdition;
        private Guid _deEdition;

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IQualityProfileService>()
                  .Setup(s => s.GetAcceptableLanguages(It.IsAny<int>(), It.IsAny<Language>()))
                  .Returns(new List<Language>());

            Mocker.SetConstant<IWorkRepository>(Mocker.Resolve<WorkRepository>());
            Mocker.SetConstant<IWorkLinkRepository>(Mocker.Resolve<WorkLinkRepository>());
            Mocker.GetMock<ISeriesRepository>().Setup(s => s.FindByIds(It.IsAny<List<int>>())).Returns(new List<Series>());
            Mocker.SetConstant<IWorkTitleService>(Mocker.Resolve<WorkTitleService>());
            Mocker.SetConstant<IWorkBindingRepository>(Mocker.Resolve<WorkBindingRepository>());
            Mocker.SetConstant<IWorkCollectionRepository>(Mocker.Resolve<WorkCollectionRepository>());
            Mocker.SetConstant<IWorkCollectionMemberRepository>(Mocker.Resolve<WorkCollectionMemberRepository>());

            _series = Builder<Series>.CreateNew()
                .With(s => s.Id = 1)
                .With(s => s.Monitored = true)
                .With(s => s.MonitorNewItems = NewItemMonitorTypes.None)
                .With(s => s.SelectedCollectionId = null)
                .Build();

            _volume1 = Guid.NewGuid();
            _chapter1 = Guid.NewGuid();
            _chapter2 = Guid.NewGuid();
            _volumeCollection = Guid.NewGuid();
            _chapterCollection = Guid.NewGuid();
            _jaEdition = Guid.NewGuid();
            _enEdition = Guid.NewGuid();
            _deEdition = Guid.NewGuid();
        }

        private static Work ForeignWork(Guid id, WorkKind kind, decimal? number)
        {
            return new Work { ForeignWorkId = id, Kind = kind, Number = number, Title = $"{kind} {number}" };
        }

        private SeriesInfo GivenInfo()
        {
            return new SeriesInfo
            {
                Series = _series,
                Works = new List<Work>
                {
                    ForeignWork(_volume1, WorkKind.Volume, 1m),
                    ForeignWork(_chapter1, WorkKind.Chapter, 1m),
                    ForeignWork(_chapter2, WorkKind.Chapter, 1.5m)
                },
                Bindings = new List<ForeignWorkBinding>
                {
                    new ForeignWorkBinding(_volume1, _chapter1),
                    new ForeignWorkBinding(_volume1, _chapter2)
                },
                Collections = new List<ForeignWorkCollection>
                {
                    new ForeignWorkCollection(new WorkCollection { ForeignCollectionId = _volumeCollection, Kind = WorkKind.Volume, Language = "ja" }, new List<Guid> { _volume1 }),
                    new ForeignWorkCollection(new WorkCollection { ForeignCollectionId = _chapterCollection, Kind = WorkKind.Chapter }, new List<Guid> { _chapter2, _chapter1 })
                }
            };
        }

        private Work StoredWork(Guid foreignId)
        {
            return Mocker.Resolve<IWorkRepository>().GetBySeriesId(_series.Id).Single(w => w.ForeignWorkId == foreignId);
        }

        [Test]
        public void should_insert_works_collections_members_and_bindings()
        {
            Subject.RefreshWorks(_series, GivenInfo());

            var works = Mocker.Resolve<IWorkRepository>().GetBySeriesId(_series.Id);
            works.Should().HaveCount(3);
            works.Should().OnlyContain(w => w.Monitored);
            StoredWork(_chapter2).Number.Should().Be(1.5m);

            var bindings = Mocker.Resolve<IWorkBindingRepository>().GetBySeriesId(_series.Id);
            bindings.Should().HaveCount(2);
            bindings.Should().OnlyContain(b => b.ParentWorkId == StoredWork(_volume1).Id);

            var collections = Mocker.Resolve<IWorkCollectionRepository>().GetBySeriesId(_series.Id);
            collections.Should().HaveCount(2);

            var chapterCollection = collections.Single(c => c.ForeignCollectionId == _chapterCollection);
            var members = Mocker.Resolve<IWorkCollectionMemberRepository>().GetBySeriesId(_series.Id)
                .Where(m => m.CollectionId == chapterCollection.Id)
                .OrderBy(m => m.Position)
                .Select(m => m.WorkId)
                .ToList();

            members.Should().Equal(StoredWork(_chapter2).Id, StoredWork(_chapter1).Id);
        }

        [Test]
        public void should_keep_binding_and_member_rows_on_unchanged_refresh()
        {
            Subject.RefreshWorks(_series, GivenInfo());

            var bindingIds = Mocker.Resolve<IWorkBindingRepository>().GetBySeriesId(_series.Id).Select(b => b.Id).ToList();
            var memberIds = Mocker.Resolve<IWorkCollectionMemberRepository>().GetBySeriesId(_series.Id).Select(m => m.Id).ToList();

            Subject.RefreshWorks(_series, GivenInfo());

            Mocker.Resolve<IWorkBindingRepository>().GetBySeriesId(_series.Id).Select(b => b.Id).Should().BeEquivalentTo(bindingIds);
            Mocker.Resolve<IWorkCollectionMemberRepository>().GetBySeriesId(_series.Id).Select(m => m.Id).Should().BeEquivalentTo(memberIds);
        }

        [Test]
        public void should_unmonitor_old_works_readded_to_series_without_works()
        {
            var info = GivenInfo();
            info.Works.ForEach(w => w.ReleaseDateUtc = DateTime.UtcNow.AddYears(-1));

            Subject.RefreshWorks(_series, info);

            Mocker.Resolve<IWorkRepository>().GetBySeriesId(_series.Id).Should().OnlyContain(w => !w.Monitored);
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_keep_monitoring_old_works_for_newly_added_series()
        {
            _series.AddOptions = new AddSeriesOptions();
            var info = GivenInfo();
            info.Works.ForEach(w => w.ReleaseDateUtc = DateTime.UtcNow.AddYears(-1));

            Subject.RefreshWorks(_series, info);

            Mocker.Resolve<IWorkRepository>().GetBySeriesId(_series.Id).Should().OnlyContain(w => w.Monitored);
        }

        [Test]
        public void should_return_only_works_with_changed_tag_data()
        {
            Subject.RefreshWorks(_series, GivenInfo());

            var info = GivenInfo();
            info.Works.Single(w => w.ForeignWorkId == _chapter1).Title = "Renamed";

            var changed = Subject.RefreshWorks(_series, info);

            changed.Should().ContainSingle(w => w.ForeignWorkId == _chapter1);
        }

        [Test]
        public void should_not_return_new_works_as_changed()
        {
            Subject.RefreshWorks(_series, GivenInfo()).Should().BeEmpty();
        }

        [Test]
        public void should_keep_local_state_when_refreshing_existing_work()
        {
            Subject.RefreshWorks(_series, GivenInfo());

            var repository = Mocker.Resolve<IWorkRepository>();
            var existing = StoredWork(_chapter1);
            existing.Monitored = false;
            existing.LastSearchTime = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            repository.Update(existing);

            var info = GivenInfo();
            info.Works.Single(w => w.ForeignWorkId == _chapter1).Title = "Renamed";

            Subject.RefreshWorks(_series, info);

            var stored = StoredWork(_chapter1);
            stored.Id.Should().Be(existing.Id);
            stored.Title.Should().Be("Renamed");
            stored.Monitored.Should().BeFalse();
            stored.LastSearchTime.Should().Be(existing.LastSearchTime);
        }

        [Test]
        public void should_keep_local_work_when_gutter_replaces_its_id()
        {
            Subject.RefreshWorks(_series, GivenInfo());

            var repository = Mocker.Resolve<IWorkRepository>();
            var existing = StoredWork(_volume1);
            existing.Monitored = false;
            repository.Update(existing);

            var realVolume = Guid.NewGuid();
            var info = GivenInfo();
            info.Works.Single(w => w.ForeignWorkId == _volume1).ForeignWorkId = realVolume;
            info.Bindings = info.Bindings.Select(b => new ForeignWorkBinding(realVolume, b.ChildWorkId)).ToList();
            info.Collections[0] = new ForeignWorkCollection(info.Collections[0].Collection, new List<Guid> { realVolume });
            info.WorkReplacements.Add(new WorkReplacement(_volume1, realVolume));

            Subject.RefreshWorks(_series, info);

            var stored = StoredWork(realVolume);
            stored.Id.Should().Be(existing.Id);
            stored.Monitored.Should().BeFalse();
            repository.GetBySeriesId(_series.Id).Should().HaveCount(3);
        }

        [Test]
        public void should_keep_missing_works_when_gutter_works_are_stale()
        {
            Subject.RefreshWorks(_series, GivenInfo());

            var info = GivenInfo();
            info.Works.RemoveAll(w => w.ForeignWorkId == _chapter2);
            info.Bindings.RemoveAll(b => b.ChildWorkId == _chapter2);
            info.Collections[1] = new ForeignWorkCollection(info.Collections[1].Collection, new List<Guid> { _chapter1 });
            info.WorksStale = true;

            Subject.RefreshWorks(_series, info);

            Mocker.Resolve<IWorkRepository>().GetBySeriesId(_series.Id).Should().HaveCount(3);
            Mocker.Resolve<IWorkBindingRepository>().GetBySeriesId(_series.Id).Should().HaveCount(2);
            var members = Mocker.Resolve<IWorkCollectionMemberRepository>().GetBySeriesId(_series.Id);
            members.Should().HaveCount(3);
            members.Select(m => (m.CollectionId, m.Position)).Should().OnlyHaveUniqueItems();
        }

        [Test]
        public void should_not_unmonitor_new_works_when_stale_list_omits_existing_works()
        {
            Subject.RefreshWorks(_series, GivenInfo());

            _series.MonitorNewItems = NewItemMonitorTypes.All;
            var newChapter = ForeignWork(Guid.NewGuid(), WorkKind.Chapter, 2m);
            newChapter.ReleaseDateUtc = DateTime.UtcNow.AddYears(-1);

            var info = GivenInfo();
            info.Works = new List<Work> { newChapter };
            info.WorksStale = true;

            Subject.RefreshWorks(_series, info);

            StoredWork(newChapter.ForeignWorkId).Monitored.Should().BeTrue();
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_use_monitor_new_items_for_works_added_later()
        {
            Subject.RefreshWorks(_series, GivenInfo());

            var chapter3 = Guid.NewGuid();
            var info = GivenInfo();
            info.Works.Add(ForeignWork(chapter3, WorkKind.Chapter, 2m));

            Subject.RefreshWorks(_series, info);

            StoredWork(chapter3).Monitored.Should().BeFalse();
        }

        [Test]
        public void should_monitor_work_added_later_to_monitored_volume()
        {
            Subject.RefreshWorks(_series, GivenInfo());

            var chapter3 = Guid.NewGuid();
            var info = GivenInfo();
            info.Works.Add(ForeignWork(chapter3, WorkKind.Chapter, 2m));
            info.Bindings.Add(new ForeignWorkBinding(_volume1, chapter3));

            Subject.RefreshWorks(_series, info);

            StoredWork(chapter3).Monitored.Should().BeTrue();
        }

        [Test]
        public void should_not_monitor_work_added_later_to_unmonitored_volume()
        {
            _series.MonitorNewItems = NewItemMonitorTypes.All;

            Subject.RefreshWorks(_series, GivenInfo());

            var volume = StoredWork(_volume1);
            volume.Monitored = false;
            Mocker.Resolve<IWorkRepository>().Update(volume);

            var chapter3 = Guid.NewGuid();
            var info = GivenInfo();
            info.Works.Add(ForeignWork(chapter3, WorkKind.Chapter, 2m));
            info.Bindings.Add(new ForeignWorkBinding(_volume1, chapter3));

            Subject.RefreshWorks(_series, info);

            StoredWork(chapter3).Monitored.Should().BeFalse();
        }

        [TestCase(true, NewItemMonitorTypes.None)]
        [TestCase(false, NewItemMonitorTypes.All)]
        public void should_monitor_partial_chapter_added_later_like_its_chapter(bool chapterMonitored, NewItemMonitorTypes monitorNewItems)
        {
            Subject.RefreshWorks(_series, GivenInfo());

            _series.MonitorNewItems = monitorNewItems;
            var chapter = StoredWork(_chapter1);
            chapter.Monitored = chapterMonitored;
            Mocker.Resolve<IWorkRepository>().Update(chapter);

            var partial = Guid.NewGuid();
            var info = GivenInfo();
            info.Works.Add(ForeignWork(partial, WorkKind.PartialChapter, 1.1m));
            info.Bindings.Add(new ForeignWorkBinding(_chapter1, partial));

            Subject.RefreshWorks(_series, info);

            StoredWork(partial).Monitored.Should().Be(chapterMonitored);
        }

        [Test]
        public void should_remove_works_and_bindings_no_longer_present()
        {
            Subject.RefreshWorks(_series, GivenInfo());

            var info = GivenInfo();
            info.Works.RemoveAll(w => w.ForeignWorkId == _chapter2);

            Subject.RefreshWorks(_series, info);

            Mocker.Resolve<IWorkRepository>().GetBySeriesId(_series.Id).Should().HaveCount(2);
            Mocker.Resolve<IWorkBindingRepository>().GetBySeriesId(_series.Id).Should().ContainSingle();
            Mocker.Resolve<IWorkCollectionMemberRepository>().GetBySeriesId(_series.Id).Should().HaveCount(2);
        }

        [Test]
        public void should_keep_existing_works_when_no_works_received()
        {
            Subject.RefreshWorks(_series, GivenInfo());

            Subject.RefreshWorks(_series, new SeriesInfo { Series = _series });

            Mocker.Resolve<IWorkRepository>().GetBySeriesId(_series.Id).Should().HaveCount(3);
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_match_synthetic_collection_by_kind()
        {
            var info = GivenInfo();
            info.Collections.Add(new ForeignWorkCollection(new WorkCollection { Kind = WorkKind.Chapter }, new List<Guid> { _chapter1 }));

            Subject.RefreshWorks(_series, info);

            var synthetic = Mocker.Resolve<IWorkCollectionRepository>().GetBySeriesId(_series.Id).Single(c => c.Synthetic);

            info = GivenInfo();
            info.Collections.Add(new ForeignWorkCollection(new WorkCollection { Kind = WorkKind.Chapter }, new List<Guid> { _chapter1 }));

            Subject.RefreshWorks(_series, info);

            Mocker.Resolve<IWorkCollectionRepository>().GetBySeriesId(_series.Id).Single(c => c.Synthetic).Id.Should().Be(synthetic.Id);
        }

        [Test]
        public void should_clear_selected_collection_when_removed()
        {
            Subject.RefreshWorks(_series, GivenInfo());

            _series.SelectedCollectionId = Mocker.Resolve<IWorkCollectionRepository>().GetBySeriesId(_series.Id)
                .Single(c => c.ForeignCollectionId == _volumeCollection).Id;

            var info = GivenInfo();
            info.Collections.RemoveAll(c => c.Collection.ForeignCollectionId == _volumeCollection);

            Subject.RefreshWorks(_series, info);

            _series.SelectedCollectionId.Should().Be(Mocker.Resolve<IWorkCollectionRepository>().GetBySeriesId(_series.Id).Single().Id);
        }

        private void GivenPreferredLanguage(Language language, int score)
        {
            Mocker.GetMock<IQualityProfileService>()
                  .Setup(s => s.GetAcceptableLanguages(_series.QualityProfileId, It.IsAny<Language>()))
                  .Returns(score > 0 ? new List<Language> { language } : new List<Language>());
        }

        private SeriesInfo GivenEditions()
        {
            var info = GivenInfo();
            info.Collections = new List<ForeignWorkCollection>
            {
                new ForeignWorkCollection(new WorkCollection { ForeignCollectionId = _jaEdition, Kind = WorkKind.Chapter, Language = "ja" }, new List<Guid> { _chapter1, _chapter2 }),
                new ForeignWorkCollection(new WorkCollection { ForeignCollectionId = _enEdition, Kind = WorkKind.Chapter, Language = "en" }, new List<Guid> { _chapter1 }),
                new ForeignWorkCollection(new WorkCollection { ForeignCollectionId = _deEdition, Kind = WorkKind.Chapter, Language = "de" }, new List<Guid> { _chapter2 })
            };

            return info;
        }

        private string SelectedLanguage()
        {
            return Mocker.Resolve<IWorkCollectionRepository>().GetBySeriesId(_series.Id).Single(c => c.Id == _series.SelectedCollectionId).Language;
        }

        [Test]
        public void should_select_collection_in_preferred_language()
        {
            GivenPreferredLanguage(Language.German, 10);

            Subject.RefreshWorks(_series, GivenEditions());

            SelectedLanguage().Should().Be("de");
        }

        [Test]
        public void should_select_english_collection_without_preferred_language()
        {
            GivenPreferredLanguage(Language.German, -10);

            Subject.RefreshWorks(_series, GivenEditions());

            SelectedLanguage().Should().Be("en");
        }

        [Test]
        public void should_select_largest_collection_without_language_match()
        {
            var info = GivenEditions();
            info.Collections.RemoveAll(c => c.Collection.Language == "en");

            Subject.RefreshWorks(_series, info);

            SelectedLanguage().Should().Be("ja");
        }

        [Test]
        public void should_keep_selected_collection_on_refresh()
        {
            Subject.RefreshWorks(_series, GivenEditions());

            var german = Mocker.Resolve<IWorkCollectionRepository>().GetBySeriesId(_series.Id).Single(c => c.Language == "de");
            _series.SelectedCollectionId = german.Id;

            Subject.RefreshWorks(_series, GivenEditions());

            _series.SelectedCollectionId.Should().Be(german.Id);
        }

        [Test]
        public void should_ignore_bindings_to_unknown_works()
        {
            var info = GivenInfo();
            info.Bindings.Add(new ForeignWorkBinding(_volume1, Guid.NewGuid()));
            info.Bindings.Add(new ForeignWorkBinding(_volume1, _chapter1));

            Subject.RefreshWorks(_series, info);

            Mocker.Resolve<IWorkBindingRepository>().GetBySeriesId(_series.Id).Should().HaveCount(2);
        }
    }
}
