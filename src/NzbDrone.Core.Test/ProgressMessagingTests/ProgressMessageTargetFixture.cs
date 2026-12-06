using System;
using System.Linq;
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
using NzbDrone.Test.Common;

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

        [Test]
        public void should_shorten_long_titles_in_client_message()
        {
            var title = "Series Title's, Series Title's, Series Title's, Series Title's, Series Title's, Series Title's, Series Title's, Series Title's, Series Title's, Series Titl";
            var logEvent = LogEventInfo.Create(LogLevel.Info, "Test", null, "Updating {0}", new object[] { title });

            var message = ProgressMessageTarget.GetClientMessage(logEvent);

            message.Should().StartWith("Updating Series Title").And.EndWith("…");
            message.Length.Should().BeLessOrEqualTo("Updating ".Length + 60);
        }

        [Test]
        public void should_not_split_surrogate_pairs_when_shortening()
        {
            var title = new string('a', 58) + "\U0001F600" + new string('b', 20);
            var logEvent = LogEventInfo.Create(LogLevel.Info, "Test", null, "Updating {0}", new object[] { title });

            var message = ProgressMessageTarget.GetClientMessage(logEvent);

            message.Should().EndWith("…");
            message.Where(char.IsSurrogate).Count().Should().BeOneOf(0, 2);
        }

        [Test]
        public void should_keep_short_values_and_paths_in_client_message()
        {
            var path = @"C:\Bibliothek\Download\Neuer Ordner\Series Title's, Series Title's, Series Title's, Series Title's, Series Title'".AsOsAgnostic();
            var logEvent = LogEventInfo.Create(LogLevel.Info, "Test", null, "Moving {0} to '{1}'", new object[] { "Series Title", path });

            ProgressMessageTarget.GetClientMessage(logEvent).Should().Be($"Moving Series Title to '{path}'");
        }
    }
}
