using System;
using System.Runtime.CompilerServices;
using FluentAssertions;
using NLog;
using NLog.Config;
using NUnit.Framework;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.ProgressMessaging;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ProgressMessagingTests
{
    [TestFixture]
    public class ProgressMessageTargetFixture : CoreTest
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        private WeakReference StartTarget()
        {
            var target = new ProgressMessageTarget(Mocker.Resolve<IEventAggregator>(), Mocker.Resolve<IManageCommandQueue>());

            LogManager.Configuration = new LoggingConfiguration();

            target.Handle(new ApplicationStartedEvent());

            return new WeakReference(target);
        }

        [Test]
        public void should_release_target_when_logging_is_reconfigured()
        {
            var configuration = LogManager.Configuration;
            WeakReference target;

            try
            {
                target = StartTarget();
            }
            finally
            {
                LogManager.Configuration = configuration;
            }

            for (var i = 0; target.IsAlive && i < 10; i++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }

            target.IsAlive.Should().BeFalse();
        }
    }
}
