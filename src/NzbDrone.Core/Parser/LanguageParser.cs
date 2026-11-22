using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation;
using NzbDrone.Core.Languages;

namespace NzbDrone.Core.Parser
{
    public static class LanguageParser
    {
        private const string BracketedIsoCodePattern = @"[\[(](?<code>[a-z]{2}(?:-(?:[a-z]{2}|\d{3}))?)[\])]";

        private static readonly Logger Logger = NzbDroneLogger.GetLogger(typeof(LanguageParser));

        private static readonly RegexReplace[] CleanSeriesTitleRegex = new[]
            {
                new RegexReplace(@".*?[_. ]((?:S\d{2}(?:E\d{2,4})*|V\d{1,3}(?:C\d{1,4})+)[_. ].*)", "$1", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)
            };

        private static readonly Regex LanguagesOnlyRegex = new(@"(?<english>\b(?:ing|eng)\b|yen[._]press|viz[._]media|kodansha[._](?:usa|comics)|dark[._]horse|dc[._]comics|marvel[._]comics|seven[._]seas|j[._]novel[._]club|one[._]peace[._]books|vertical[._]comics|square[._]enix[._]manga|tokyopop|del[._]rey[._]manga)|(?<italian>\b(?:ita|italian)\b)|(?<german>(?:swiss)?german\b|videomann|ger[. ]dub|\bger\b|\bband\b|\bbd\b(?=[._\s]?\d))|(?<flemish>flemish)|(?<greek>greek)|(?<french>(?:_|\b)(?:FR|VF|VF2|VFF|VFI|VFQ|TRUEFRENCH|FRENCH|FRE|FRA|FRAN[CÇ]AIS)(?:_|\b))|(?<russian>\b(?:rus|ru)\b|Том[а]?[\s_.]*\d|Глав[аы][\s_.]*\d)|(?<hungarian>\b(?:HUNDUB|HUN)\b)|(?<hebrew>\bHebDub\b)|(?<polish>\b(?:PL\W?DUB|DUB\W?PL|LEK\W?PL|PL\W?LEK)\b)|(?<chinese>\[(?:CH[ST]|BIG5|GB)\]|简|繁|字幕|国语音轨[.+]|第\d+[卷册话]|[卷册]\d+)|(?<chinesejapanese>中日)|(?<bulgarian>\bbgaudio\b)|(?<spanishcatalan>SPA-CAT)|(?<spanish>\b(?:español|castellano|esp|spa(?!\(Latino\)))\b)|(?<ukrainian>\b(?:\dx?)?(?:ukr))|(?<thai>\b(?:THAI)\b|เล่ม(?:ที่)?[\s_.]*\d|[บตอ]ทที่[\s_.]*\d|ตอนที่[\s_.]*\d)|(?<romanian>\b(?:RoDubbed|ROMANIAN)\b)|(?<catalan>\(cat\)|[-,. ]cat[. ](?:DD|subs)|\b(?:catalan|catalán)\b)|(?<latvian>\b(?:lat|lav|lv)\b)|(?<turkish>\b(?:tur)\b)|(?<urdu>\burdu\b)|(?<romansh>\b(?:romansh|rumantsch|romansch)\b)|(?<georgian>\b(?:geo|ka|kat|georgian)\b)|(?<irish>\b(?:irish|gaeilge)\b)|(?<japanese>\(JA\)|\bJAP\b|\bJPN\b|\bnihon\b|\bnippon\b|\bnihongo\b|\d+巻|第\d+話)|(?<korean>제?\d+[권회화장]|\d*시즌)|(?<portuguese>[_. ]por[_. ])|(?<original>\b(?:orig|original)\b)", RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private static readonly Regex LanguageRegex = new(@$"(?:{LanguagesOnlyRegex})(?!(?:[-_. ](?:{LanguagesOnlyRegex}))*[-_. ]subs?)",
                                                                RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private static readonly Regex CaseSensitiveLanguageRegex = new(@"(?:(?i)(?<!SUB[\W|_|^]))(?:(?<lithuanian>\bLT\b)|(?<czech>\bCZ\b)|(?<polish>\bPL\b)|(?<bulgarian>\bBG\b)|(?<slovak>\bSK\b)|(?<german>\bDE\b))(?:(?i)(?![\W|_|^]SUB))", RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private static readonly Regex BracketedIsoCodeRegex = new(BracketedIsoCodePattern, RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex TrailingBracketedIsoCodeRegex = new(@"[ _.-]*" + BracketedIsoCodePattern + "$", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex GermanDualLanguageRegex = new(@"(?<!WEB[-_. ]?)\bDL\b", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex GermanMultiLanguageRegex = new(@"\bML\b", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex EnglishReleaseGroupRegex = new(@"[(\[](?:[^()\[\]]*?[,+&]\s*)?(?:1r0n|danke-Empire|LuCaZ|Stick|Oak|kaOak|Ushi|Rillant|nao|DigitalMangaFan|CleanBookGuy|XRA-Empire|Shellshock|Digital-Empire)\s*[,+&)\]]", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        public static List<Language> ParseReleaseLanguages(string releaseTokens, string title)
        {
            var languages = ParseLanguages(releaseTokens, title);

            if (languages.Count == 1 && languages[0] == Language.Unknown &&
                releaseTokens.IsNotNullOrWhiteSpace() &&
                EnglishReleaseGroupRegex.IsMatch(releaseTokens) &&
                !ContainsCjk(title ?? releaseTokens))
            {
                return new List<Language> { Language.English };
            }

            return languages;
        }

        public static string RemoveTrailingLanguageTag(string seriesTitle, out string languageTag)
        {
            languageTag = null;

            var match = seriesTitle.IsNullOrWhiteSpace() ? Match.Empty : TrailingBracketedIsoCodeRegex.Match(seriesTitle);

            if (!match.Success || match.Index == 0 || IsoLanguages.Find(match.Groups["code"].Value) == null)
            {
                return seriesTitle;
            }

            languageTag = match.Value.Trim(' ', '_', '.', '-');

            return seriesTitle.Substring(0, match.Index);
        }

        public static List<Language> ParseLanguages(string title)
        {
            return ParseLanguages(title, title);
        }

        private static List<Language> ParseLanguages(string title, string scriptTitle)
        {
            if (title.IsNullOrWhiteSpace())
            {
                return new List<Language> { Language.Unknown };
            }

            foreach (var regex in CleanSeriesTitleRegex)
            {
                if (regex.TryReplace(ref title))
                {
                    break;
                }
            }

            var lowerTitle = title.ToLowerInvariant();

            var languages = new List<Language>();

            if (lowerTitle.Contains("spanish"))
            {
                languages.Add(Language.Spanish);
            }

            if (lowerTitle.Contains("danish"))
            {
                languages.Add(Language.Danish);
            }

            if (lowerTitle.Contains("dutch"))
            {
                languages.Add(Language.Dutch);
            }

            if (lowerTitle.Contains("japanese"))
            {
                languages.Add(Language.Japanese);
            }

            if (lowerTitle.Contains("icelandic"))
            {
                languages.Add(Language.Icelandic);
            }

            if (lowerTitle.Contains("mandarin") || lowerTitle.Contains("cantonese") || lowerTitle.Contains("chinese"))
            {
                languages.Add(Language.Chinese);
            }

            if (lowerTitle.Contains("korean"))
            {
                languages.Add(Language.Korean);
            }

            if (lowerTitle.Contains("russian"))
            {
                languages.Add(Language.Russian);
            }

            if (lowerTitle.Contains("polish"))
            {
                languages.Add(Language.Polish);
            }

            if (lowerTitle.Contains("vietnamese"))
            {
                languages.Add(Language.Vietnamese);
            }

            if (lowerTitle.Contains("swedish"))
            {
                languages.Add(Language.Swedish);
            }

            if (lowerTitle.Contains("norwegian"))
            {
                languages.Add(Language.Norwegian);
            }

            if (lowerTitle.Contains("finnish"))
            {
                languages.Add(Language.Finnish);
            }

            if (lowerTitle.Contains("turkish"))
            {
                languages.Add(Language.Turkish);
            }

            if (lowerTitle.Contains("portuguese"))
            {
                languages.Add(Language.Portuguese);
            }

            if (lowerTitle.Contains("hungarian"))
            {
                languages.Add(Language.Hungarian);
            }

            if (lowerTitle.Contains("hebrew"))
            {
                languages.Add(Language.Hebrew);
            }

            if (lowerTitle.Contains("arabic"))
            {
                languages.Add(Language.Arabic);
            }

            if (lowerTitle.Contains("hindi"))
            {
                languages.Add(Language.Hindi);
            }

            if (lowerTitle.Contains("malayalam"))
            {
                languages.Add(Language.Malayalam);
            }

            if (lowerTitle.Contains("ukrainian"))
            {
                languages.Add(Language.Ukrainian);
            }

            if (lowerTitle.Contains("bulgarian"))
            {
                languages.Add(Language.Bulgarian);
            }

            if (lowerTitle.Contains("slovak"))
            {
                languages.Add(Language.Slovak);
            }

            if (lowerTitle.Contains("brazilian") || lowerTitle.Contains("dublado"))
            {
                languages.Add(Language.PortugueseBrazil);
            }

            if (lowerTitle.Contains("latino"))
            {
                languages.Add(Language.SpanishLatino);
            }

            if (lowerTitle.Contains("latvian"))
            {
                languages.Add(Language.Latvian);
            }

            if (lowerTitle.Contains("azerbaijani") || lowerTitle.Contains("azerbaijan"))
            {
                languages.Add(Language.Azerbaijani);
            }

            if (lowerTitle.Contains("uzbek") || lowerTitle.Contains("uzbekistan"))
            {
                languages.Add(Language.Uzbek);
            }

            var regexLanguages = RegexLanguage(title);

            if (regexLanguages.Any())
            {
                languages.AddRange(regexLanguages);
            }

            if (lowerTitle.Contains("english"))
            {
                languages.Add(Language.English);
            }

            if (!languages.Any())
            {
                var cjk = DetectCjkLanguage(title);

                if (cjk == Language.Chinese && scriptTitle.IsNotNullOrWhiteSpace() && DetectCjkLanguage(scriptTitle) == Language.Japanese)
                {
                    cjk = Language.Japanese;
                }

                languages.Add(cjk ?? Language.Unknown);
            }

            if (languages.Count == 1 && languages.Single() == Language.German)
            {
                if (GermanDualLanguageRegex.IsMatch(title))
                {
                    Logger.Trace("Adding original language because the release title contains German DL tag");
                    languages.Add(Language.Original);
                }
                else if (GermanMultiLanguageRegex.IsMatch(title))
                {
                    Logger.Trace("Adding original language and English because the release title contains German ML tag");
                    languages.Add(Language.Original);
                    languages.Add(Language.English);
                }
            }

            return languages.DistinctBy(l => (int)l).ToList();
        }

        private static List<Language> RegexLanguage(string title)
        {
            var languages = new List<Language>();

            // Case sensitive
            var caseSensitiveMatch = CaseSensitiveLanguageRegex.Match(title);

            if (caseSensitiveMatch.Groups["lithuanian"].Captures.Any())
            {
                languages.Add(Language.Lithuanian);
            }

            if (caseSensitiveMatch.Groups["czech"].Captures.Any())
            {
                languages.Add(Language.Czech);
            }

            if (caseSensitiveMatch.Groups["polish"].Captures.Any())
            {
                languages.Add(Language.Polish);
            }

            if (caseSensitiveMatch.Groups["bulgarian"].Captures.Any())
            {
                languages.Add(Language.Bulgarian);
            }

            if (caseSensitiveMatch.Groups["slovak"].Captures.Any())
            {
                languages.Add(Language.Slovak);
            }

            if (caseSensitiveMatch.Groups["german"].Captures.Any())
            {
                languages.Add(Language.German);
            }

            // Case insensitive
            var matches = LanguageRegex.Matches(title);

            foreach (Match match in matches)
            {
                if (match.Groups["english"].Success)
                {
                    languages.Add(Language.English);
                }

                if (match.Groups["italian"].Captures.Any())
                {
                    languages.Add(Language.Italian);
                }

                if (match.Groups["german"].Captures.Any())
                {
                    languages.Add(Language.German);
                }

                if (match.Groups["flemish"].Captures.Any())
                {
                    languages.Add(Language.Flemish);
                }

                if (match.Groups["greek"].Captures.Any())
                {
                    languages.Add(Language.Greek);
                }

                if (match.Groups["french"].Success)
                {
                    languages.Add(Language.French);
                }

                if (match.Groups["russian"].Success)
                {
                    languages.Add(Language.Russian);
                }

                if (match.Groups["dutch"].Success)
                {
                    languages.Add(Language.Dutch);
                }

                if (match.Groups["hungarian"].Success)
                {
                    languages.Add(Language.Hungarian);
                }

                if (match.Groups["hebrew"].Success)
                {
                    languages.Add(Language.Hebrew);
                }

                if (match.Groups["polish"].Success)
                {
                    languages.Add(Language.Polish);
                }

                if (match.Groups["chinese"].Success)
                {
                    languages.Add(Language.Chinese);
                }

                if (match.Groups["chinesejapanese"].Success)
                {
                    languages.Add(Language.Chinese);
                    languages.Add(Language.Japanese);
                }

                if (match.Groups["bulgarian"].Success)
                {
                    languages.Add(Language.Bulgarian);
                }

                if (match.Groups["ukrainian"].Success)
                {
                    languages.Add(Language.Ukrainian);
                }

                if (match.Groups["spanish"].Success)
                {
                    languages.Add(Language.Spanish);
                }

                if (match.Groups["thai"].Success)
                {
                    languages.Add(Language.Thai);
                }

                if (match.Groups["romanian"].Success)
                {
                    languages.Add(Language.Romanian);
                }

                if (match.Groups["catalan"].Success)
                {
                    languages.Add(Language.Catalan);
                }

                if (match.Groups["spanishcatalan"].Success)
                {
                    languages.Add(Language.Spanish);
                    languages.Add(Language.Catalan);
                }

                if (match.Groups["latvian"].Success)
                {
                    languages.Add(Language.Latvian);
                }

                if (match.Groups["turkish"].Success)
                {
                    languages.Add(Language.Turkish);
                }

                if (match.Groups["urdu"].Success)
                {
                    languages.Add(Language.Urdu);
                }

                if (match.Groups["romansh"].Success)
                {
                    languages.Add(Language.Romansh);
                }

                if (match.Groups["georgian"].Success)
                {
                    languages.Add(Language.Georgian);
                }

                if (match.Groups["irish"].Success)
                {
                    languages.Add(Language.Irish);
                }

                if (match.Groups["japanese"].Success)
                {
                    languages.Add(Language.Japanese);
                }

                if (match.Groups["korean"].Success)
                {
                    languages.Add(Language.Korean);
                }

                if (match.Groups["portuguese"].Success)
                {
                    languages.Add(Language.Portuguese);
                }

                if (match.Groups["original"].Success)
                {
                    languages.Add(Language.Original);
                }
            }

            foreach (Match match in BracketedIsoCodeRegex.Matches(title))
            {
                var isoLanguage = IsoLanguages.Find(match.Groups["code"].Value);

                if (isoLanguage == null || languages.Contains(isoLanguage.Language))
                {
                    continue;
                }

                languages.Add(isoLanguage.Language);
            }

            return languages;
        }

        private static bool ContainsCjk(string title)
        {
            return title.EnumerateRunes().Any(r => (r.Value >= 0x1100 && r.Value <= 0x11FF) ||
                                                   (r.Value >= 0x2E80 && r.Value <= 0x9FFF) ||
                                                   (r.Value >= 0xA960 && r.Value <= 0xA97F) ||
                                                   (r.Value >= 0xAC00 && r.Value <= 0xD7FF) ||
                                                   (r.Value >= 0xF900 && r.Value <= 0xFAFF) ||
                                                   (r.Value >= 0xFE30 && r.Value <= 0xFE4F) ||
                                                   (r.Value >= 0xFF10 && r.Value <= 0xFF19) ||
                                                   (r.Value >= 0xFF21 && r.Value <= 0xFF3A) ||
                                                   (r.Value >= 0xFF41 && r.Value <= 0xFF5A) ||
                                                   (r.Value >= 0xFF66 && r.Value <= 0xFFDC) ||
                                                   (r.Value >= 0x1AFF0 && r.Value <= 0x1B16F) ||
                                                   (r.Value >= 0x20000 && r.Value <= 0x3FFFF));
        }

        private static Language DetectCjkLanguage(string title)
        {
            var hanCount = 0;

            foreach (var c in title)
            {
                if (c >= 0x3040 && c <= 0x30FF)
                {
                    return Language.Japanese;
                }

                if (c >= 0xAC00 && c <= 0xD7AF)
                {
                    return Language.Korean;
                }

                if (c >= 0x4E00 && c <= 0x9FFF)
                {
                    hanCount++;
                }
            }

            return hanCount >= 2 ? Language.Chinese : null;
        }
    }
}
