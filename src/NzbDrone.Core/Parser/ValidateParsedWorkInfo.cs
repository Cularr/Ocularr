using NLog;
using NzbDrone.Common.Instrumentation;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Parser
{
    public static class ValidateParsedWorkInfo
    {
        private static readonly Logger Logger = NzbDroneLogger.GetLogger(typeof(ValidateParsedWorkInfo));

        public static bool ValidateForSeriesType(ParsedWorkInfo parsedWorkInfo, Series series, bool warnIfInvalid = true)
        {
            if (parsedWorkInfo.IsChronological && series.Ordering == Order.Hierarchical)
            {
                var message = $"Found chronological-style chapter for non-chronological series: {series}";

                if (warnIfInvalid)
                {
                    Logger.Warn(message);
                }
                else
                {
                    Logger.Debug(message);
                }

                return false;
            }

            return true;
        }
    }
}
