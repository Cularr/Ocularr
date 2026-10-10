using System;
using System.Runtime.CompilerServices;
using FluentAssertions;
using NLog;
using NUnit.Framework;
using NzbDrone.Core.Jobs;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.JobTests
{
    [TestFixture]
    public class SchedulerFixture : CoreTest
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        private WeakReference StartAndStopScheduler()
        {
            var scheduler = new Scheduler(Mocker.Resolve<ITaskManager>(), Mocker.Resolve<IManageCommandQueue>(), LogManager.GetCurrentClassLogger());

            scheduler.Handle(new ApplicationStartedEvent());
            scheduler.Handle(new ApplicationShutdownRequested(true));

            return new WeakReference(scheduler);
        }

        [Test]
        public void should_release_scheduler_after_shutdown()
        {
            var scheduler = StartAndStopScheduler();

            for (var i = 0; scheduler.IsAlive && i < 10; i++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }

            scheduler.IsAlive.Should().BeFalse();
        }
    }
}
