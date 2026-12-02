using System.Text.RegularExpressions;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.Parser;

// These are functions shared between different parser functions
// they are not intended to be used outside of them parsing.
internal static class ParserCommon
{
    internal const string OfficialPlatforms = @"Manga[\s._-]?Plus|Comikey|INKR|Tapas|Lezhin|Tappytoon";

    internal static readonly Regex PlaceholderTitleRegex = new(@"^\s*(?:vol(?:ume)?|ch(?:apter)?|issue|book|part|tome|band|episode|#)?\.?\s*#?\s*[0-9]+(?:[.,][0-9]+)?\s*$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    internal static readonly RegexReplace[] PreSubstitutionRegex = new[]
    {
        // Raw manga sites prefix their domain, remove it
        new RegexReplace(@"^(?:www\.)?(?:13DL|DLRAW|Manga-?Zip|RawDevArt|Rawkuma|Manga1001|KLManga|SenManga)\.(?:app|info|net|com|org|me|to|io)[-_](?=[a-z])", string.Empty, RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"^\[(?<title>[^\[\]]+)\](?=[-_. ]*(?:V(?:ol(?:ume)?)?|T(?:ome)?|Band)\.?[_. ]?\d)", "${title}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"(?<![\p{L}\p{N}])Chp(?=\.?[-_ ]*\d)", "Ch", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"(?:(?<=#[ ]?)|(?<number>\d+))(?<fraction>[½¼¾])", FractionToDecimal, RegexOptions.Compiled),

        new RegexReplace(@"^(?<title>.+?)(?<![-_. ])(?<!(?:^|[-_. ])(?:V(?:ol(?:ume)?)?|Ch(?:ap(?:ter)?)?|c|#|Issue|No|T(?:ome)?)\.?)[-_. ]+(?<issue>0\d{2,3}(?:\.\d{1,2})?)(?=[ ]+(?:(?<paren>\()|\[)(?:(?:19|20)\d{2}-(?:0[1-9]|1[0-2])(?:-(?:0[1-9]|[12]\d|3[01]))?|(?:0[1-9]|1[0-2])(?:-(?:0[1-9]|[12]\d|3[01]))?[- ](?:19|20)\d{2})(?(paren)\)|\]))", "${title} #${issue}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"(?<=[(\[])(?:0?[1-9]|1[0-2])-(?=(?:19|20)\d{2}[)\]])", string.Empty, RegexOptions.Compiled),

        new RegexReplace(@"^(?=(?:[\[(][^\])]*[\])][ ]?)*[\[(][^\])]*コミック[\])]|.*[\[(](?:DL版|電子版)[\])])(?:\[\d{6,8}\][ ]?)?(?<tags>(?:[\[(][^\])]*[\])][ ]?)*)(?<title>[^\[\]()]+?)(?<=[\p{IsHiragana}\p{IsKatakana}\p{IsCJKUnifiedIdeographs}々])(?<=\p{L})[ ]+(?<volume>\d{1,3})(?=[ ]*(?:[\[(]|$))", "${tags}${title} 第${volume}巻", RegexOptions.Compiled),

        new RegexReplace(@"^\((?:一般|成年)コミック\)[_ ]*\[[^\]]+\][_ ]*", string.Empty, RegexOptions.Compiled),

        new RegexReplace(@"^[(\[](?:(?:一般|成年)コミック・)?雑誌[)\]][_ ]*", string.Empty, RegexOptions.Compiled),

        new RegexReplace(@"[ ]\((?:Monthly|Weekly)[ ][^()]+[ ](?:19|20)\d{2}-(?:0[1-9]|1[0-2])\)(?=[ ]*\()", string.Empty, RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"^\[(?<group>[^\]]+)\][ ](?<title>.+?\S)[ ]-[ ]Vol\.[ ]?\d{1,4}[ ]\[(?<date>(?:19|20)\d{2}-\d{2}-\d{2})\]$", "${title} - ${date} [${group}]", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"(?<![\p{L}\p{N}])Vol\.TBD(?=[_ ]+Ch\.?[_ ]*\d)", string.Empty, RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"^BD[_. ]+FR[-_. ]+", string.Empty, RegexOptions.IgnoreCase | RegexOptions.Compiled),

        // Scene comic and manga eBooks prefix the publisher, remove it
        new RegexReplace(@"^(?:[a-z0-9&'!]+(?:\.[a-z0-9&'!]+)*\.-\.|(?:Dark\.Horse(?:\.Manga)?|Yen\.Press|Viz(?:\.Media)?|Kodansha(?:\.USA|\.Comics)?|Seven\.Seas(?:\.Entertainment)?|Square\.Enix(?:\.Manga)?|Vertical(?:\.Comics)?|Tokyopop|Digital\.Manga(?:\.Inc)?|Dynamite(?:\.Entertainment)?|IDW(?:\.Publishing)?|Image(?:\.Comics)?|DC(?:\.Comics)?|Marvel(?:\.Comics)?|Boom(?:\.Studios)?|Titan(?:\.Comics)?|Oni\.Press|Fantagraphics|Andrews\.Mcmeel)-|(?:Viz\.Media|Kodansha\.(?:USA|Comics)|Yen\.Press|Seven\.Seas(?:\.Entertainment)?|Square\.Enix(?:\.Manga)?)\.)(?<title>.+\.(?:(?:(?:Comic|Manga)\.)?(?:[a-z0-9]+\.)?eBook|(?:HYBRID\.)?COMIC)(?:-[a-z0-9]+)?)$", "${title}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"\.(?<year>(?:19|20)\d{2})\.No\.(?<issue>\d{1,4})(?!.*[-_. ](?:V(?:ol(?:ume)?)?|Ch(?:ap(?:ter)?)?|c)[-_. ]*\d)(?=\..*\.COMIC(?:[.-]|$))", ".v${year}.#${issue}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"\.Vol\.(?<volume>\d{1,3})\.No\.(?<issue>\d{1,4})(?!.*[-_. ](?:V(?:ol(?:ume)?)?|Ch(?:ap(?:ter)?)?|c)[-_. ]*\d)(?=\..*\.COMIC(?:[.-]|$))", ".v${volume}.#${issue}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"\.No\.(?<issue>\d{1,4})(?!.*[-_. ](?:V(?:ol(?:ume)?)?|Ch(?:ap(?:ter)?)?|c)[-_. ]*\d)(?=\..*\.COMIC(?:[.-]|$))", ".#${issue}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"(?<=[ ._])Vol\.?[ ._]?(?<volume>\d{1,3})[ ._]+(?-i:No)\.?[ ._]?(?<issue>\d{1,4})(?!\d)(?=(?:\D|(?<!\d)(?:19|20)\d{2}(?!\d)|(?<![a-z])c2c(?![a-z]))*$)", "v${volume} #${issue}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"(?<=[ ._])(?-i:No)\.?[ ._]?(?<issue>\d{1,4})(?!\d)(?=(?:\D|(?<!\d)(?:19|20)\d{2}(?!\d)|(?<![a-z])c2c(?![a-z]))*$)", "#${issue}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"(?<=[ ._])v(?:ol\.?)?(?<year>(?:19|20)\d{2})(?<separator>[ ._]+)(?<issue>\d{1,4})(?=[ ._(]|$)", "v${year}${separator}#${issue}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        // Chinese releases with website prefix, Chinese title, chapter range
        new RegexReplace(@"^\[[^\]]*?(?:www\.)?[-a-z0-9]+\.(?:com|net|org|io|de|ts|is|moe)[^\]]*\](?<chinesetitle>[\u4E00-\u9FCC]+)\[第?(?<chapter>\d{1,4}(?:-\d{1,4})?)话?\](?:\[[^\]]+\])*[._](?<title>[^V]+?)\.?V(?<volume>\d{1,2})(?<rest>.+?)$", "${title} V${volume}C${chapter} ${rest}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        // Chinese releases with website prefix and full volume (no chapter range)
        new RegexReplace(@"^\[[^\]]*?(?:www\.)?[-a-z0-9]+\.(?:com|net|org|io|de|ts|is|moe)[^\]]*\](?<chinesetitle>[\u4E00-\u9FCC]+)\[全\d+话?\](?:\[[^\]]+\])*[._](?<title>[^V]+?)\.?V(?<volume>\d{1,2})(?<rest>.+?)$", "${title}.V${volume}${rest}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        // Korean series without volume number, replace with V01Cxxx and remove releasedate
        new RegexReplace(@"\.E(\d{2,4})\.\d{6}\.(.*-(F1RST|NEXT))$", ".V01C$1.$2", RegexOptions.Compiled),

        // Some Chinese fansub releases contain both English and Chinese titles, remove the Chinese title and replace with normal fansub pattern
        new RegexReplace(@"^\[(?:(?<subgroup>[^\]]+?)(?:[\u4E00-\u9FCC]+)?)\]\[(?<title>[^\]]+?)(?:\s(?<chinesetitle>[\u4E00-\u9FCC][^\]]*?))\]\[(?:(?:[\u4E00-\u9FCC]+?)?(?<chapter>\d{1,4})(?:[\u4E00-\u9FCC]+?)?)\]", "[${subgroup}] ${title} - ${chapter} - ", RegexOptions.Compiled),

        // Chinese LoliHouse/ZERO/Lilith-Raws/Skymoon-Raws/orion origin releases don't use the expected brackets, normalize using brackets
        new RegexReplace(@"^\[(?<subgroup>[^\]]*?(?:LoliHouse|ZERO|Lilith-Raws|Skymoon-Raws|orion origin)[^\]]*?)\](?<title>[^\[\]]+?)(?: - (?<chapter>[0-9-]+)\s*|\[第?(?<chapter>[0-9]+(?:-[0-9]+)?)话?(?:END|完)?\])\[", "[${subgroup}][${title}][${chapter}][", RegexOptions.Compiled),

        // Most Chinese fansub releases contain additional brackets/separators for chinese and non-chinese titles, remove junk first and if it has S0x as volume number, convert it to Vx
        new RegexReplace(@"^\[(?<subgroup>[^\]]+)\](?:\s?★[^\[ -]+\s?)?\[?(?:(?<chinesetitle>(?=[^\]]*?[\u4E00-\u9FCC])[^\]]*?)(?:\]\[|\s*[_/·]\s*)){0,2}(?<title>[^\[\]]+?)(?:\s(?:S?(?<!\d+)((0)(?<volume>\d)|(?<volume>[1-9]\d))(?!\d+)))\]?(?:\[\d{4}\])?\[第?(?<chapter>[0-9]+(?:-[0-9]+)?)(?:话|集)?(?: ?END|完| ?Fin)?\]", "[${subgroup}] ${title} V${volume}C${chapter} ", RegexOptions.Compiled),

        // Some Chinese releases don't include a separation between Chinese and English titles within the same bracketed group
        new RegexReplace(@"^\[(?<subgroup>[^\]]+)\]\[(?<chinesetitle>(?<![^a-zA-Z0-9])[^a-zA-Z0-9]+)(?<title>[^\]]+?)\](?:\[\d{4}\])?\[第?(?<chapter>[0-9]+(?:-[0-9]+)?)(?:话|集)?(?: ?END|完| ?Fin)?\]", "[${subgroup}] ${title} - ${chapter} ", RegexOptions.Compiled),

        // Chinese volume packs, that may not actually have the full volume so treated as multi-chapter
        new RegexReplace(@"^\[(?<subgroup>[^\]]+)\](?:\s?★[^\[ -]+\s?)?\[?(?:(?<chinesetitle>(?=[^\]]*?[\u4E00-\u9FCC])[^\]]*?)(?:\]\[|\s*[_/·]\s*)){0,2}(?<title>[^\]]+?)\]?(?:\[\d{4}\])?\[(?:第|全)?(?<chapter>[0-9]{1,4}-[0-9]{1,4})(?:话|集)?\](?:\[(?<language>.+?)\+.+?\])[_. ](?<title>.+?)S(?<volume>[0-9]{1,2})(?<rest>.+?)$", "${title}V${volume}C${chapter}.${language}${rest}", RegexOptions.Compiled),

        // Chinese volume packs, that actually have the full volume so treated as multi-chapter
        new RegexReplace(@"^\[(?<subgroup>[^\]]+)\](?:\s?★[^\[ -]+\s?)?\[?(?:(?<chinesetitle>(?=[^\]]*?[\u4E00-\u9FCC])[^\]]*?)(?:\]\[|\s*[_/·]\s*)){0,2}(?<title>[^\]]+?)\]?(?:\[\d{4}\])?\[(?:全)?(?<chapter>[0-9]{1,4})(?:话|集)?\](?:\[(?<language>.+?)\+.+?\])[_. ](?<title>.+?)S(?<volume>[0-9]{1,2})(?<rest>.+?)$", "${title}V${volume}.${language}${rest}", RegexOptions.Compiled),

        // Most Chinese fansub releases contain additional brackets/separators for chinese and non-chinese titles, remove junk and replace with normal fansub pattern
        new RegexReplace(@"^\[(?<subgroup>[^\]]+)\](?:\s?★[^\[ -]+\s?)?\[?(?:(?<chinesetitle>(?=[^\]]*?[\u4E00-\u9FCC])[^\]]*?)(?:\]\[|\s*[_/·]\s*)){0,2}(?<title>[^\]]+?)\]?(?:\[\d{4}\])?\[第?(?<chapter>[0-9]{1,4}(?:-[0-9]{1,4})?)(?:话|集)?(?: ?END|完| ?Fin)?\]", "[${subgroup}] ${title} - ${chapter} ", RegexOptions.Compiled),

        // Some Chinese fansub releases contain both Chinese and English titles, remove the Chinese title first and if it has S0x as volume number, convert it to Vx
        new RegexReplace(@"^\[(?<subgroup>[^\]]+)\](?:\s)(?:(?<chinesetitle>(?=[^\]]*?[\u4E00-\u9FCC])[^\]]*?)(?:\s/\s))(?<title>[^\[\]]+?)(?:\s(?:S?(?<!\d+)((0)(?<volume>\d)|(?<volume>[1-9]\d))(?!\d+)))(?:[- ]+)(?<chapter>[0-9]+(?:-[0-9]+)?)话?(?:END|完)?", "[${subgroup}] ${title} V${volume}C${chapter} ", RegexOptions.Compiled),

        // Some Chinese fansub releases contain both English and Chinese titles, remove the Chinese title and replace with normal fansub pattern
        new RegexReplace(@"^\[(?<subgroup>[^\]]+)\](?:\s)(?:(?<title>[^\]]+?)(?:\s/\s))(?<chinesetitle>(?=[^\]]*?[\u4E00-\u9FCC])[^\]]*?)(?:[- ]+)(?<chapter>[0-9]+(?:-[0-9]+)?(?![a-z]))话?(?:END|完)?", "[${subgroup}] ${title} - ${chapter} ", RegexOptions.Compiled),

        // Some Chinese fansub releases contain both Chinese and English titles, remove the Chinese title and replace with normal fansub pattern
        new RegexReplace(@"^\[(?<subgroup>[^\]]+)\](?:\s)(?:(?<chinesetitle>(?=[^\]]*?[\u4E00-\u9FCC])[^\]]*?)(?:\s/\s))(?<title>[^\]]+?)(?:[- ]+)(?<chapter>[0-9]+(?:-[0-9]+)?(?![a-z]))话?(?:END|完)?", "[${subgroup}] ${title} - ${chapter} ", RegexOptions.Compiled),

        // GM-Team releases with lots of square brackets
        new RegexReplace(@"^\[(?<subgroup>[^\]]+)\](?:(?<chinesubgroup>\[(?=[^\]]*?[\u4E00-\u9FCC])[^\]]*\])+)\[(?<title>[^\]]+?)\](?<junk>\[[^\]]+\])*\[(?<chapter>[0-9]+(?:-[0-9]+)?)( END| Fin)?\]", "[${subgroup}] ${title} - ${chapter} ", RegexOptions.Compiled),

        // Some Chinese fansub releases contain both Chinese and English titles separated by | instead of /, remove the Chinese title and replace with normal fansub pattern
        new RegexReplace(@"^\[(?<subgroup>[^\]]+)\](?:\s)(?:(?<chinesetitle>(?=[^\]]*?[\u4E00-\u9FCC])[^\]]*?)(?:\s\|\s))(?<title>[^\]]+?)(?:[- ]+)(?<chapter>[0-9]+(?:-[0-9]+)?(?![a-z]))话?(?:END|完)?", "[${subgroup}] ${title} - ${chapter} ", RegexOptions.Compiled),

        // Spanish releases with information in brackets
        new RegexReplace(@"^(?<title>.+?(?=[ ._-]\()).+?\((?<year>\d{4})\/(?<info>S[^\/]+)", "${title} (${year}) - ${info} ", RegexOptions.Compiled),
    };

    internal static readonly RegexReplace FractionNumberRegex = new(@"^(?<number>\d*)(?<fraction>[½¼¾])$", FractionToDecimal, RegexOptions.Compiled);

    internal static readonly RegexReplace[] ComicIssuePreSubstitutionRegex =
    [
        new RegexReplace(@"^\((?:19|20)\d{2}-(?:0[1-9]|1[0-2])\)[ ]+(?=\S)", string.Empty, RegexOptions.Compiled),

        new RegexReplace(@"^(?<title>(?:(?!,|(?<![\p{L}])(?:V(?:ol(?:ume)?)?s?|Books?|Band|Bände|Bd|Tom[eo]s?|T|Тома?|Ch(?:ap(?:ters?)?)?|Chapitres?|Ep(?:isode)?s?|Cap(?:[íi]tulo)?s?|Kap(?:itel)?|Part|S|E|x|(?-i:[ciI])|(?<!-)(?-i:C)|(?-i:C)(?=\d)|Глав[аы]|Issues?|No)[-_. ]*\d|\d[ ]*(?:[,+&~–—-]|bis|à)[ ]*\d|[第巻話권卷册화章장话]|เล่ม|บทที่|ตอนที่).)+?),[ ]+(?:19|20)\d{2}-\d{2}-\d{2}[ ]+\(#?(?<issue>\d{1,4})\)", "${title} #${issue}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"^(?<title>(?:(?!(?<![\p{L}])(?:V(?:ol(?:ume)?)?s?|Books?|Band|Bände|Bd|Tom[eo]s?|T|Тома?|Ch(?:ap(?:ters?)?)?|Chapitres?|Ep(?:isode)?s?|Cap(?:[íi]tulo)?s?|Kap(?:itel)?|Part|S|E|x|(?-i:[ciI])|(?<!-)(?-i:C)|(?-i:C)(?=\d)|Глав[аы]|Issues?|No)[-_. ]*\d|\d[ ]*(?:[,+&~–—-]|bis|à)[ ]*\d|[第巻話권卷册화章장话]|เล่ม|บทที่|ตอนที่).)+?)[ ]+vol\.?[ ]?(?<year>(?:19|20)\d{2})[ ]+(?:#(?<issue>\d{1,4})|(?<issue>\d{3}))(?=[ ]*\(|[ ]+(?:19|20)\d{2}$|$)", "${title} V${year} #${issue}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"^(?<title>(?:(?!(?<![\p{L}])(?:V(?:ol(?:ume)?)?s?|Books?|Band|Bände|Bd|Tom[eo]s?|T|Тома?|Ch(?:ap(?:ters?)?)?|Chapitres?|Ep(?:isode)?s?|Cap(?:[íi]tulo)?s?|Kap(?:itel)?|Part|S|E|x|(?-i:[ciI])|(?<!-)(?-i:C)|(?-i:C)(?=\d)|Глав[аы]|Issues?|No)[-_. ]*\d|\d[ ]*(?:[,+&~–—-]|bis|à)[ ]*\d|[第巻話권卷册화章장话]|เล่ม|บทที่|ตอนที่).)+?)[ ]+vol\.?[ ]?\d{1,2}[ ]+(?:#(?<issue>\d{1,4})|(?<issue>\d{3}))(?=[ ]*\(|[ ]+(?:19|20)\d{2}$|$)", "${title} #${issue}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"^(?<title>(?:(?!(?<![\p{L}])(?:V(?:ol(?:ume)?)?s?|Books?|Band|Bände|Bd|Tom[eo]s?|T|Тома?|Ch(?:ap(?:ters?)?)?|Chapitres?|Ep(?:isode)?s?|Cap(?:[íi]tulo)?s?|Kap(?:itel)?|Part|S|E|x|(?-i:[ciI])|(?<!-)(?-i:C)|(?-i:C)(?=\d)|Глав[аы]|Issues?|No)[-_. ]*\d|\d[ ]*(?:[,+&~–—-]|bis|à)[ ]*\d|[第巻話권卷册화章장话]|เล่ม|บทที่|ตอนที่).)+?)[ ]+v\d{1,2}[ ]+(?<issue>\d{3})[ ]+(?:19|20)\d{2}$", "${title} #${issue}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"^(?<title>(?:(?!(?<![\p{L}])(?:V(?:ol(?:ume)?)?s?|Books?|Band|Bände|Bd|Tom[eo]s?|T|Тома?|Ch(?:ap(?:ters?)?)?|Chapitres?|Ep(?:isode)?s?|Cap(?:[íi]tulo)?s?|Kap(?:itel)?|Part|S|E|x|(?-i:[ciI])|(?<!-)(?-i:C)|(?-i:C)(?=\d)|Глав[аы]|Issues?|No)[-_. ]*\d|\d[ ]*(?:[,+&~–—-]|bis|à)[ ]*\d|[第巻話권卷册화章장话]|เล่ม|บทที่|ตอนที่).)+?)(?<![-–—~])(?<!(?:^|[-_. ])(?:V(?:ol(?:ume)?)?s?|Books?|Band|Bände|Bd|Tom[eo]s?|T(?:ome)?|Тома?|Ch(?:ap(?:ters?)?)?|Chapitres?|Ep(?:isode)?s?|Cap(?:[íi]tulo)?s?|Kap(?:itel)?|Глав[аы]|Part|#|Issues?|No)[-_. ]{0,3}(?:\d{1,4})?)(?<!(?:^|[_. ])[ci][-_. ]{0,3}(?:\d{1,4})?)(?<!-(?-i:[ciI])[-_. ]{0,3}(?:\d{1,4})?)(?:[ ]+#[ ]*|(?<![-–—~_. ])(?<!(?:^|[-_. ])(?:V(?:ol(?:ume)?)?s?|Books?|Band|Bände|Bd|Tom[eo]s?|T(?:ome)?|Тома?|Ch(?:ap(?:ters?)?)?|Chapitres?|Ep(?:isode)?s?|Cap(?:[íi]tulo)?s?|Kap(?:itel)?|Глав[аы]|Part|#|Issues?|No)[-_. ]{0,3}(?:\d{1,4})?)(?<!(?:^|[_. ])[ci][-_. ]{0,3}(?:\d{1,4})?)(?<!-(?-i:[ciI])[-_. ]{0,3}(?:\d{1,4})?)[ ]+)(?<issue>\d{1,4})[ ]+V(?<year>(?:19|20)\d{2})(?=[ ]*\(|$)", "${title} V${year} #${issue}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"^(?<title>(?:(?!(?<![\p{L}])(?:V(?:ol(?:ume)?)?s?|Books?|Band|Bände|Bd|Tom[eo]s?|T|Тома?|Ch(?:ap(?:ters?)?)?|Chapitres?|Ep(?:isode)?s?|Cap(?:[íi]tulo)?s?|Kap(?:itel)?|Part|S|E|x|(?-i:[ciI])|(?<!-)(?-i:C)|(?-i:C)(?=\d)|Глав[аы]|Issues?|No)[-_. ]*\d|\d[ ]*(?:[,+&~–—-]|bis|à)[ ]*\d|[第巻話권卷册화章장话]|เล่ม|บทที่|ตอนที่).)+?)[ ]+-[ ]+(?:19|20)\d{2}[ ]+-[ ]+(?<issue>\d{1,4})(?=[ ]*[(\[]|$)", "${title} #${issue}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"^(?<title>(?:(?!(?<![\p{L}])(?:V(?:ol(?:ume)?)?s?|Books?|Band|Bände|Bd|Tom[eo]s?|T|Тома?|Ch(?:ap(?:ters?)?)?|Chapitres?|Ep(?:isode)?s?|Cap(?:[íi]tulo)?s?|Kap(?:itel)?|Part|S|E|x|(?-i:[ciI])|(?<!-)(?-i:C)|(?-i:C)(?=\d)|Глав[аы]|Issues?|No)[-_. ]*\d|\d[ ]*(?:[,+&~–—-]|bis|à)[ ]*\d|[第巻話권卷册화章장话]|เล่ม|บทที่|ตอนที่).)+?)(?<![-–—~_. ])(?<!(?:^|[-_. ])(?:V(?:ol(?:ume)?)?s?|Books?|Band|Bände|Bd|Tom[eo]s?|T(?:ome)?|Тома?|Ch(?:ap(?:ters?)?)?|Chapitres?|Ep(?:isode)?s?|Cap(?:[íi]tulo)?s?|Kap(?:itel)?|Глав[аы]|Part|#|Issues?|No)[-_. ]{0,3}(?:\d{1,4})?)(?<!(?:^|[_. ])[ci][-_. ]{0,3}(?:\d{1,4})?)(?<!-(?-i:[ciI])[-_. ]{0,3}(?:\d{1,4})?)[ ]+(?<issue>\d{1,4})[ ]+[{\[(](?:19|20)\d{2}-\d{2}-\d{2}[\]})]", "${title} #${issue}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"^(?<title>(?:(?!(?<![\p{L}])(?:V(?:ol(?:ume)?)?s?|Books?|Band|Bände|Bd|Tom[eo]s?|T|Тома?|Ch(?:ap(?:ters?)?)?|Chapitres?|Ep(?:isode)?s?|Cap(?:[íi]tulo)?s?|Kap(?:itel)?|Part|S|E|x|(?-i:[ciI])|(?<!-)(?-i:C)|(?-i:C)(?=\d)|Глав[аы]|Issues?|No)[-_. ]*\d|\d[ ]*(?:[,+&~–—-]|bis|à)[ ]*\d|[第巻話권卷册화章장话]|เล่ม|บทที่|ตอนที่).)+?)(?<![-–—~_. ])(?<!(?:^|[-_. ])(?:V(?:ol(?:ume)?)?s?|Books?|Band|Bände|Bd|Tom[eo]s?|T(?:ome)?|Тома?|Ch(?:ap(?:ters?)?)?|Chapitres?|Ep(?:isode)?s?|Cap(?:[íi]tulo)?s?|Kap(?:itel)?|Глав[аы]|Part|#|Issues?|No)[-_. ]{0,3}(?:\d{1,4})?)(?<!(?:^|[_. ])[ci][-_. ]{0,3}(?:\d{1,4})?)(?<!-(?-i:[ciI])[-_. ]{0,3}(?:\d{1,4})?)[ ]+(?<issue>\d{1,4})(?=[ ]+\d{1,3}p[ ])", "${title} #${issue}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"^(?<title>(?:(?!(?<![\p{L}])(?:V(?:ol(?:ume)?)?s?|Books?|Band|Bände|Bd|Tom[eo]s?|T|Тома?|Ch(?:ap(?:ters?)?)?|Chapitres?|Ep(?:isode)?s?|Cap(?:[íi]tulo)?s?|Kap(?:itel)?|Part|S|E|x|(?-i:[ciI])|(?<!-)(?-i:C)|(?-i:C)(?=\d)|Глав[аы]|Issues?|No)[-_. ]*\d|\d[ ]*(?:[,+&~–—-]|bis|à)[ ]*\d|[第巻話권卷册화章장话]|เล่ม|บทที่|ตอนที่).)+?)(?<![-–—~_. ])(?<!(?:^|[-_. ])(?:V(?:ol(?:ume)?)?s?|Books?|Band|Bände|Bd|Tom[eo]s?|T(?:ome)?|Тома?|Ch(?:ap(?:ters?)?)?|Chapitres?|Ep(?:isode)?s?|Cap(?:[íi]tulo)?s?|Kap(?:itel)?|Глав[аы]|Part|#|Issues?|No)[-_. ]{0,3}(?:\d{1,4})?)(?<!(?:^|[_. ])[ci][-_. ]{0,3}(?:\d{1,4})?)(?<!-(?-i:[ciI])[-_. ]{0,3}(?:\d{1,4})?)[ ]+(?<issue>\d{3})(?=[ ]+\((?:19|20)\d{2}\))", "${title} #${issue}", RegexOptions.IgnoreCase | RegexOptions.Compiled),
    ];

    internal static readonly RegexReplace[] PathPreSubstitutionRegex = new[]
    {
        // Volume and chapter number separated by a space (S02 01)
        new RegexReplace(@"(?<separator>^|[-_. ])V(?<volume>(?<!\d+)\d{1,2}(?!\d+)) (?<chapter>(?<!\d+)\d{1,2}(?!\d+))(?!\d+)", "${separator}V${volume}C${chapter}", RegexOptions.IgnoreCase | RegexOptions.Compiled),
    };

    internal static readonly RegexReplace WebsitePrefixRegex = new(@"^(?:(?:\[|\()\s*(?:[^\]\)]*?\s+)?)?(?:www\.)?[-a-z0-9-]{1,256}\.(?<!Naruto-Kun\.)(?:[a-z]{2,6}\.[a-z]{2,6}|xn--[a-z0-9-]{4,}|[a-z]{2,})\b(?:\s*(?:\]|\))|[ -]{2,})[ -]*",
        string.Empty,
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    internal static readonly RegexReplace WebsitePostfixRegex = new(@"(?:\[\s*)?(?:www\.)?[-a-z0-9-]{1,256}\.(?:xn--[a-z0-9-]{4,}|[a-z]{2,6})\b(?:\s*\])$",
        string.Empty,
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    internal static readonly RegexReplace CleanTorrentSuffixRegex = new(@"\[(?:ettv|rartv|rarbg|cttv|publichd)\]$",
        string.Empty,
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static string FractionToDecimal(Match match)
    {
        var number = match.Groups["number"].Value;
        var fraction = match.Groups["fraction"].Value switch
        {
            "½" => ".5",
            "¼" => ".25",
            _ => ".75"
        };

        return (number.Length > 0 ? number : "0") + fraction;
    }

    internal static bool IsRealTitle(string title)
    {
        return title.IsNotNullOrWhiteSpace() && !PlaceholderTitleRegex.IsMatch(title);
    }
}
