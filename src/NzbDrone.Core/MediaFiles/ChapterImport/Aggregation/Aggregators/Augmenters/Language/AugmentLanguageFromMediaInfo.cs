using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators.Augmenters.Language
{
    public class AugmentLanguageFromMediaInfo : IAugmentLanguage
    {
        public int Order => 4;
        public string Name => "MediaInfo";

        public AugmentLanguageResult AugmentLanguage(LocalWork localWork, DownloadClientItem downloadClientItem)
        {
            if (localWork.MediaInfo == null)
            {
                return null;
            }

            // LanguageISO is a single IETF BCP 47 language tag (e.g., "en", "ja", "zh-TW")
            var languageISO = localWork.MediaInfo.LanguageISO;

            if (languageISO.IsNullOrWhiteSpace())
            {
                return null;
            }

            var languages = new List<Languages.Language>();

            // Handle comma-separated language codes
            var languageCodes = languageISO.Split(',', ';')
                .Select(l => l.Trim())
                .Where(l => l.IsNotNullOrWhiteSpace());

            foreach (var languageCode in languageCodes)
            {
                var language = IsoLanguages.Find(languageCode)?.Language ?? IsoLanguages.Find(languageCode.Split('-')[0])?.Language;
                languages.AddIfNotNull(language);
            }

            if (languages.Count == 0)
            {
                return null;
            }

            return new AugmentLanguageResult(languages, Confidence.MediaInfo);
        }
    }
}
