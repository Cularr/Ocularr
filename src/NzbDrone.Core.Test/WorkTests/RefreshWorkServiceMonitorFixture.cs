using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    public partial class RefreshWorkServiceFixture
    {
        [TestCase(NewItemMonitorTypes.None, false)]
        [TestCase(NewItemMonitorTypes.All, true)]
        [TestCase(NewItemMonitorTypes.InEdition, true)]
        public void should_use_monitor_new_items_for_works_added_later(NewItemMonitorTypes monitorNewItems, bool monitored)
        {
            Subject.RefreshWorks(_series, GivenInfo());

            _series.MonitorNewItems = monitorNewItems;
            var chapter3 = Guid.NewGuid();
            var info = GivenInfo();
            info.Works.Add(ForeignWork(chapter3, WorkKind.Chapter, 2m));

            Subject.RefreshWorks(_series, info);

            StoredWork(chapter3).Monitored.Should().Be(monitored);
            Mocker.GetMock<IWorkLayoutService>().Verify(v => v.Recalculate(_series, It.Is<List<Work>>(w => w.Count == 1 && w[0].ForeignWorkId == chapter3)), Times.Once());
        }

        [Test]
        public void should_let_added_and_newly_bound_works_inherit_after_layout()
        {
            Subject.RefreshWorks(_series, GivenInfo());

            var chapter3 = Guid.NewGuid();
            var volume2 = Guid.NewGuid();
            var info = GivenInfo();
            info.Works.Add(ForeignWork(chapter3, WorkKind.Chapter, 2m));
            info.Works.Add(ForeignWork(volume2, WorkKind.Volume, 2m));
            info.Bindings.Add(new ForeignWorkBinding(volume2, _chapter2));
            Mocker.GetMock<IWorkInheritanceService>()
                  .Setup(s => s.Inherit(_series.Id, It.Is<List<Work>>(w => w.Any(x => x.ForeignWorkId == chapter3)), It.IsAny<List<WorkBinding>>()))
                  .Callback(() => Mocker.GetMock<IWorkLayoutService>().Verify(v => v.Recalculate(_series, It.IsAny<List<Work>>()), Times.Exactly(2)));

            Subject.RefreshWorks(_series, info);

            Mocker.GetMock<IWorkInheritanceService>()
                  .Verify(v => v.Inherit(_series.Id, It.Is<List<Work>>(w => w.Select(x => x.ForeignWorkId).ToHashSet().SetEquals(new[] { chapter3, volume2 })), It.Is<List<WorkBinding>>(b => b.Single().ChildWorkId == StoredWork(_chapter2).Id)), Times.Once());
        }

        [Test]
        public void should_not_filter_works_of_the_first_refresh_by_edition()
        {
            Subject.RefreshWorks(_series, GivenInfo());

            Mocker.GetMock<IWorkLayoutService>().Verify(v => v.Recalculate(_series, It.Is<List<Work>>(w => w.Count == 0)), Times.Once());
        }
    }
}
