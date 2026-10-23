using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Languages;

namespace NzbDrone.Core.Indexers.Nyaa
{
    public class NyaaRssParser : TorrentRssParser
    {
        protected override List<Language> GetLanguages(XElement item)
        {
            var category = item.FindDecendants("categoryId").FirstOrDefault()?.Value?.Trim();

            return category switch
            {
                "3_1" => new List<Language> { Language.English },
                "3_3" => new List<Language> { Language.Original },
                _ => new List<Language>()
            };
        }
    }
}
