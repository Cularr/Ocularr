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

        public AugmentLanguageResult AugmentLanguage(LocalChapter localChapter, DownloadClientItem downloadClientItem)
        {
            if (localChapter.MediaInfo == null)
            {
                return null;
            }

            // LanguageISO is a single IETF BCP 47 language tag (e.g., "en", "ja", "zh-TW")
            var languageISO = localChapter.MediaInfo.LanguageISO;

            if (languageISO.IsNullOrWhiteSpace())
            {
                return null;
            }

            var languages = new List<Languages.Language>();

            // Handle comma-separated language codes
            var languageCodes = languageISO.Split(',', ';')
                .Select(l => l.Split('-')[0].Trim())
                .Where(l => l.IsNotNullOrWhiteSpace());

            foreach (var languageCode in languageCodes)
            {
                var language = IsoLanguages.Find(languageCode)?.Language;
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
