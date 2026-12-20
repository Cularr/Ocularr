using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.Profiles.Delay
{
    public enum DelayProfileBypass
    {
        None,
        HighestQuality,
        CustomFormatScore
    }

    public static class DelayProfileBypassExtensions
    {
        public static DelayProfileBypass GetBypass(this DelayProfile delayProfile, RemoteWork remoteWork)
        {
            if (remoteWork.Release.DownloadProtocol != delayProfile.PreferredProtocol)
            {
                return DelayProfileBypass.None;
            }

            var qualityProfile = remoteWork.Series.QualityProfile.Value;

            if (delayProfile.BypassIfHighestQuality)
            {
                var qualityComparer = new QualityModelComparer(qualityProfile);
                var bestQualityInProfile = qualityProfile.LastAllowedQuality();

                if (qualityComparer.Compare(remoteWork.ParsedWorkInfo.Quality.Quality, bestQualityInProfile) >= 0)
                {
                    return DelayProfileBypass.HighestQuality;
                }
            }

            if (delayProfile.BypassIfAboveCustomFormatScore && remoteWork.CustomFormatScore >= delayProfile.MinimumCustomFormatScore)
            {
                return DelayProfileBypass.CustomFormatScore;
            }

            return DelayProfileBypass.None;
        }
    }
}
