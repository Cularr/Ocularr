using NLog;
using NzbDrone.Common.Instrumentation;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Parser
{
    public static class ValidateParsedChapterInfo
    {
        private static readonly Logger Logger = NzbDroneLogger.GetLogger(typeof(ValidateParsedChapterInfo));

        public static bool ValidateForSeriesType(ParsedChapterInfo parsedChapterInfo, Series series, bool warnIfInvalid = true)
        {
            if (parsedChapterInfo.IsDaily && series.Ordering == Order.Hierarchical)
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
