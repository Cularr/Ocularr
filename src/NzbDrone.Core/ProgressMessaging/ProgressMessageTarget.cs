using System;
using System.Globalization;
using System.IO;
using System.Linq;
using NLog;
using NLog.Config;
using NLog.Targets;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.ProgressMessaging
{
    public class ProgressMessageTarget : Target, IHandle<ApplicationStartedEvent>
    {
        private const int MaxClientValueLength = 60;

        private readonly IEventAggregator _eventAggregator;
        private readonly IManageCommandQueue _commandQueueManager;
        private LoggingRule _rule;

        public ProgressMessageTarget(IEventAggregator eventAggregator, IManageCommandQueue commandQueueManager)
        {
            _eventAggregator = eventAggregator;
            _commandQueueManager = commandQueueManager;
        }

        protected override void Write(LogEventInfo logEvent)
        {
            var command = ProgressMessageContext.CommandModel;

            if (!IsClientMessage(logEvent, command))
            {
                return;
            }

            if (!ProgressMessageContext.LockReentrancy())
            {
                return;
            }

            try
            {
                _commandQueueManager.SetMessage(command, GetClientMessage(logEvent));
                _eventAggregator.PublishEvent(new CommandUpdatedEvent(command));
            }
            finally
            {
                ProgressMessageContext.UnlockReentrancy();
            }
        }

        public static string GetClientMessage(LogEventInfo logEvent)
        {
            if (logEvent.Parameters is not { Length: > 0 })
            {
                return logEvent.FormattedMessage;
            }

            try
            {
                return new LogEventInfo(logEvent.Level, logEvent.LoggerName, logEvent.FormatProvider ?? CultureInfo.InvariantCulture, logEvent.Message, logEvent.Parameters.Select(ShortenValue).ToArray()).FormattedMessage;
            }
            catch (FormatException)
            {
                return logEvent.FormattedMessage;
            }
        }

        private static object ShortenValue(object value)
        {
            var text = value is string or Series ? value.ToString() : null;

            if (text == null || text.Length <= MaxClientValueLength || Path.IsPathRooted(text))
            {
                return value;
            }

            var end = MaxClientValueLength - 1;

            if (char.IsHighSurrogate(text[end - 1]))
            {
                end--;
            }

            return $"{text[..end].TrimEnd()}…";
        }

        private bool IsClientMessage(LogEventInfo logEvent, CommandModel command)
        {
            if (command == null || !command.Body.SendUpdatesToClient)
            {
                return false;
            }

            return logEvent.Properties.ContainsKey("Status");
        }

        public void Handle(ApplicationStartedEvent message)
        {
            _rule = new LoggingRule("*", LogLevel.Trace, this);

            LogManager.Configuration.AddTarget("ProgressMessagingLogger", this);
            LogManager.Configuration.LoggingRules.Add(_rule);
            LogManager.ReconfigExistingLoggers();
        }
    }
}
