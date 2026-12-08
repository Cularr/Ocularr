using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class MonitoredEditionLayoutFixture : CoreTest
    {
        private SeriesWorks _seriesWorks;
        private WorkCollection _selected;
        private WorkCollection _hidden;
        private Work _volume;
        private Work _chapter;
        private Work _hiddenVolume;
        private Work _hiddenChapter;
        private Work _sharedChapter;

        [SetUp]
        public void Setup()
        {
            _selected = new WorkCollection { Id = 10, Monitored = true };
            _hidden = new WorkCollection { Id = 20 };

            _volume = new Work { Id = 1, Kind = WorkKind.Volume, Number = 1 };
            _chapter = new Work { Id = 2, Kind = WorkKind.Chapter, Number = 1 };
            _hiddenVolume = new Work { Id = 3, Kind = WorkKind.Volume, Number = 1 };
            _hiddenChapter = new Work { Id = 4, Kind = WorkKind.Chapter, Number = 2 };
            _sharedChapter = new Work { Id = 5, Kind = WorkKind.Chapter, Number = 3 };

            _seriesWorks = new SeriesWorks
            {
                Works = new List<Work> { _volume, _chapter, _hiddenVolume, _hiddenChapter, _sharedChapter },
                Collections = new List<WorkCollection> { _selected, _hidden },
                Members = new List<WorkCollectionMember>
                {
                    new WorkCollectionMember { CollectionId = _selected.Id, WorkId = _volume.Id, Position = 1 },
                    new WorkCollectionMember { CollectionId = _hidden.Id, WorkId = _hiddenVolume.Id, Position = 1 }
                },
                Bindings = new List<WorkBinding>
                {
                    new WorkBinding { ParentWorkId = _volume.Id, ChildWorkId = _chapter.Id },
                    new WorkBinding { ParentWorkId = _volume.Id, ChildWorkId = _sharedChapter.Id },
                    new WorkBinding { ParentWorkId = _hiddenVolume.Id, ChildWorkId = _hiddenChapter.Id },
                    new WorkBinding { ParentWorkId = _hiddenVolume.Id, ChildWorkId = _sharedChapter.Id }
                }
            };
        }

        private List<int> MonitoredEditionIds()
        {
            _seriesWorks.ApplyLayout(_selected.Id);

            return _seriesWorks.Works.Where(w => w.InMonitoredEdition).Select(w => w.Id).ToList();
        }

        [Test]
        public void should_cover_only_selected_edition_when_hidden_edition_is_not_monitored()
        {
            MonitoredEditionIds().Should().BeEquivalentTo(new[] { _volume.Id, _chapter.Id, _sharedChapter.Id });
        }

        [Test]
        public void should_cover_monitored_hidden_edition_too()
        {
            _hidden.Monitored = true;

            MonitoredEditionIds().Should().BeEquivalentTo(_seriesWorks.Works.Select(w => w.Id));
        }

        [Test]
        public void should_cover_shared_chapter_when_only_hidden_edition_is_monitored()
        {
            _selected.Monitored = false;
            _hidden.Monitored = true;

            MonitoredEditionIds().Should().BeEquivalentTo(new[] { _hiddenVolume.Id, _hiddenChapter.Id, _sharedChapter.Id });
        }

        [Test]
        public void should_cover_nothing_when_no_edition_is_monitored()
        {
            _selected.Monitored = false;

            MonitoredEditionIds().Should().BeEmpty();
        }

        [Test]
        public void should_cover_nothing_without_editions()
        {
            _seriesWorks.Collections.Clear();
            _seriesWorks.Members.Clear();

            _seriesWorks.ApplyLayout(null);

            _seriesWorks.Works.Should().OnlyContain(w => !w.InMonitoredEdition);
        }

        [Test]
        public void should_return_works_whose_monitored_edition_changed()
        {
            _seriesWorks.ApplyLayout(_selected.Id);
            _hidden.Monitored = true;

            var changed = _seriesWorks.ApplyLayout(_selected.Id);

            changed.Select(w => w.Id).Should().BeEquivalentTo(new[] { _hiddenVolume.Id, _hiddenChapter.Id });
        }
    }
}
