using System.Text.RegularExpressions;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.Parser;

// These are functions shared between different parser functions
// they are not intended to be used outside of them parsing.
internal static class ParserCommon
{
    internal const string OfficialPlatforms = @"Manga[\s._-]?Plus|Comikey|INKR|Tapas|Lezhin|Tappytoon";

    internal const string VolumeSuffix = @"[巻권卷册]";
    internal const string VolumeMarker = @"(?:V(?:ol(?:ume)?s?)?|T(?:om[eo]s?)?|Band|Bände|Bd\.?|Books|" + VolumeSuffix + @"|เล่ม(?:ที่)?|Том[а]?)";
    internal const string DottedIssueLabel = @"\d{1,4}(?:\.\d{1,2})?\.[A-Z]{1,4}";
    internal const string VolumeIssuePrefix = VolumeNumber + @"[ ]Issue[ ]";

    private const string ChapterWords = @"Ch(?:ap(?:ters?)?)?|Chapitres?|Ep(?:isode)?s?|Cap(?:[íi]tulo)?s?|Kap(?:itel)?|Глав[аы]|Issues?|No";
    private const string ChapterMarker = @"(?<!\p{L})(?:" + ChapterWords + @"|c)[-_. ]*\d|" + NativeMarker;
    private const string NativeMarker = @"[第巻話권卷册화章장话]|เล่ม|บทที่|ตอนที่";
    private const string ComicTitleBoundary = @"(?<![\p{L}])(?:V(?:ol(?:ume)?)?s?|Books?|Band|Bände|Bd|Tom[eo]s?|T|Тома?|" + ChapterWords + @"|Part|S|E|x|(?-i:[ciI])|(?<!-)(?-i:C)|(?-i:C)(?=\d))[-_. ]*\d|" + NativeMarker + @"|\d[ ]*(?:[,+&~–—-]|bis|à)[ ]*\d";
    private const string VolumeNumber = @"Volume[ ]\d{1,3}";
    private const string ScenePublishers = @"451\.Media|Ablaze(?:\.Publishing)?|Abrams\.ComicArts|Andrews\.McMeel(?:\.Books)?|Antarctic\.Press|Archie\.Comic\.Publications|AWA\.Studios|Boom\.Studios|Cross\.Cult|Digital\.Manga(?:\.Inc)?|Europe\.Comics|Fantagraphics(?:\.Books)?|Fire\.Ant\.Entertainment|Fun\.Guy\.Comics|Heritage\.House|IDW\.Publishing|Image\.Comics|Iron\.Circus\.Comics|Kodansha(?:\.USA|\.Comics)?|Lerner\.Publishing\.Group|Mad\.Cave(?:\.Studios(?:\.Inc)?)?|Oni\.Press|Rapture\.Productions|Scholastic\.Inc|Seven\.Seas(?:\.Entertainment)?|Silver\.Sprocket|Sprea|Square\.Enix(?:\.Manga)?|Tidalwave\.Productions|Titan\.Comics|Tokyopop(?:\.Verlag)?|Top\.Shelf\.Productions|Vault\.Comics|Viz\.Media|White\.Ash\.Comics|Yen\.Press";
    private const string AmbiguousScenePublishers = @"Archie(?:\.Comics)?|Boom|Dark\.Horse(?:\.Comics|\.Manga)?|DC(?:\.Comics)?|Dynamite(?:\.Entertainment)?|IDW|Image|Kana|Marvel(?:\.Comics)?|Panini|Titan|Vertical(?:\.Comics)?|Viz";
    private const string SceneNumber = @"(?:^|\.)(?:(?:V(?:ol(?:ume)?)?|No?|Ch(?:ap(?:ter)?)?|Issue|T(?:om[eo])?|Band|Bd|Part(?!\.(?:19|20)\d{2}\.))\.?|#)\d";
    private const string SceneYear = @"(?:19|20)\d{2}(?=(?:\.[a-z]+)*\.(?:Comic|Manga|Magazine)(?:\.[a-z0-9]+)*\.eBook-[a-z0-9]+$)";
    private const string SceneSubtitleYear = @"(?:(?<=\p{L}\.(?!Season\.)[a-z]+\.\d\.)(?:[a-z]+\.)+)?" + SceneYear;
    private const string DuplicateSuffixOrEnd = @"(?:[ ]\(\d+\))?$";

    internal static readonly Regex PlaceholderTitleRegex = new(@"^\s*(?:vol(?:ume)?|ch(?:apter)?|issue|book|part|tome|band|episode|#)?\.?\s*#?\s*[0-9]+(?:[.,][0-9]+)?\s*$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    internal static readonly RegexReplace SceneRepostSuffixRegex = new(@"(?<=\.eBook-[a-z0-9]+)(?:-(?:FTP|[a-z0-9]{4})|[ ]\[[a-z0-9]{8,12}\])$", string.Empty, RegexOptions.IgnoreCase | RegexOptions.Compiled);

    internal static readonly RegexReplace[] ScenePreSubstitutionRegex = new[]
    {
        // Scene reposts lose the separator after the publisher
        new RegexReplace(@"^(?<publisher>" + ScenePublishers + "|" + AmbiguousScenePublishers + @")\.(?!-\.)(?=.+\.eBook-[a-z0-9]+-FTP$)", "${publisher}.-.", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        SceneRepostSuffixRegex,

        new RegexReplace(@"^(?!.*" + SceneNumber + @")(?<title>.+?)\.Book\.(?<volume>\d{1,3})\.(?=(?:.+\.)?" + SceneYear + ")", "${title}.Vol.${volume}.", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        // Scene manga volumes without a volume marker
        new RegexReplace(@"^(?!.*" + SceneNumber + @")(?<title>(?:(?:Kodansha|Seven\.Seas|Tokyopop|Viz|Yen\.Press)[.-].+?|.+?\.(?:Compendium|Omnibus)))\.(?<volume>\d{1,3})\.(?=" + SceneSubtitleYear + ")", "${title}.Vol.${volume}.", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"^(?!.*" + SceneNumber + @")(?<title>.+?)\.(?<issue>\d)\.(?=" + SceneSubtitleYear + ")", "${title}.#${issue}.", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"\.Nr?(?<issue>\d{1,4})\.(?=" + SceneYear + ")", ".#${issue}.", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"\.N(?:o\.)?(?<issue>\d{1,4}-\d{1,4})\.(?<year>" + SceneYear + ")", ".#${issue}.(${year})", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"^(?!.*" + SceneNumber + @")(?<title>.+?)\.(?:19|20)\d{2}-(?:19|20)\d{2}(?=\..*\." + SceneYear + ")", "${title}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        // Scene one-shots only have a year, it isn't an issue number
        new RegexReplace(@"^(?!.*" + SceneNumber + @")(?<title>.+?)(?<!\.\d{1,3})\.(?<year>" + SceneYear + ")", "${title}.(${year})", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        // Scene comic and manga eBooks prefix the publisher, remove it
        new RegexReplace(@"^(?:[a-z0-9&'!]+(?:\.[a-z0-9&'!]+)*\.-\.|(?:" + ScenePublishers + "|" + AmbiguousScenePublishers + @")-|(?:" + ScenePublishers + @")\.)(?<title>.+\.(?:(?:(?:Comic|Manga)\.)?(?:[a-z0-9]+\.)?eBook|(?:HYBRID\.)?COMIC)(?:-[a-z0-9]+)?)$", "${title}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"(?:^|(?<=\\))(?<title>(?:(?!\d{2}\b)[^\\])+?)\((?<tag>(?!(?:Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec|Spring|Summer|Fall|Autumn|Winter|Monthly|Weekly))\p{L}[^\d()\[\]]*?),?(?<![ ])[ ]+(?<year>(?:19|20)\d{2})\)(?![ ]-[ ]\d)", "${title}(${tag}) (${year})", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"^COMIC[ ](?=\S.*[ ]cb[rz]$)", string.Empty, RegexOptions.Compiled),
    };

    internal static readonly RegexReplace[] PreSubstitutionRegex = new[]
    {
        // Raw manga sites prefix their domain, remove it
        new RegexReplace(@"^(?:www\.)?(?:13DL|DLRAW|Manga-?Zip|RawDevArt|Rawkuma|Manga1001|KLManga|SenManga)\.(?:app|info|net|com|org|me|to|io)[-_](?=[a-z])", string.Empty, RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"^\[(?<title>[^\[\]]+)\](?=[-_. ]*(?:V(?:ol(?:ume)?)?|T(?:ome)?|Band)\.?[_. ]?\d)", "${title}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"(?<![\p{L}\p{N}])Chp(?=\.?[-_ ]*\d)", "Ch", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"(?<=(?:^|(?<!\d)[-_. ])V(?:ol(?:ume)?)?\.?[ ]?\d{1,3})(?:[ ]-[ ]|[ ._])(?<year>(?:19|20)\d{2})(?=$|[ ]*[(\[])", " (${year})", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"(?<=(?:^|[-_. ])Vol(?:ume)?\.?[ ]?\d{1,3})[ ]-[ ](?<issue>\d{3})(?=[ ]+\((?:19|20)\d{2}\))", " #${issue}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"(?<=\S)[ ](?:19|20)\d{2}-(?:19|20)\d{2}(?=[ ]*(?:[(\[]|$))", string.Empty, RegexOptions.Compiled),

        new RegexReplace(@"^#\d{1,3}[ ]-[ ](?=[^#]+#\d)", string.Empty, RegexOptions.Compiled),

        new RegexReplace(@"(?<=(?:^|[-_. ])C(?:h(?:ap(?:ter)?)?)?\.?[ ]?\d{1,4}(?:[ ][^\s()\[\]]+)*)[ ]v\d{1,2}$", string.Empty, RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"(?<=[-_. ])(?<chapter>c\d{1,4}(?:\.\d{1,2})?(?:-c?\d{1,4}(?:\.\d{1,2})?)?)(?:x\d{1,2})?[ ]\((?<volume>v\d{1,3})\)", "${volume} ${chapter}", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new RegexReplace(@"(?<=(?:^|[-_. ])v\d{1,3})[ ][(\[](?<chapter>c\d{1,4}(?:-\d{1,4})?)[)\]]", " ${chapter}", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new RegexReplace(@"(?<=(?:^|[-_. ])c\d{1,4}(?:\.\d{1,2})?-)c(?=\d{1,4}(?!\d))", string.Empty, RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"(?<=^|[-_. \[(])V(?:ol(?:ume)?)?\.?[ ]?(?<first>\d{1,3})[ ]?-[ ]?V(?:ol(?:ume)?)?\.?[ ]?(?<last>\d{1,3})(?=$|[ ._]*[()\[\]]|[ ._])", "Vol.${first}-${last}", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new RegexReplace(@"(?<=^|[-_. \[(])Vol(?:ume)?\.?[ ]?(?<first>\d{1,3})[ ]-[ ](?<last>\d{1,2}(?=$|[ ]*[(\[]|[ ]+(?:Complete|END)\b)|\d{3}(?=[ ]+(?:Complete|END)\b))", "Vol.${first}-${last}", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new RegexReplace(@"(?<=[ ._]Chapters[ ._]\d{1,4}-\d{1,4})[ ._]Pack$", string.Empty, RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new RegexReplace(@"(?<=[ ._])(?:TPB|Book)[ ._]?(?=\d{1,3}-\d{1,3}(?!\d))", "Vol.", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new RegexReplace(@"(?<=\S)[ ](?<tag>\[[\p{L} ]+\])[ ](?<volume>vol\.?[ ]?\d{1,3}(?:-\d{1,3})?)(?=$|[ ._])", " ${volume} ${tag}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"(?<!^#\d.*)(?<!Comic)(?:[ ]-)?[ ]Book[ ]?(?=\d{1,2}(?:$|[ ]*[(\[]))", " v", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new RegexReplace(@"(?<=[ ._])(?:(?-i:INT)|Int[ée]grale)[ ._]?(?=\d{1,3}(?!\d))", "Intégrale T", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new RegexReplace(@"(?<=[ ._])(?:Volumen|Cilt)[ ._]?(?=\d{1,3}(?!\d))", "v", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new RegexReplace(@"(?<=[ ._])(?<volume>\d{1,3})[ ]Том$", "v${volume}", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new RegexReplace(@"(?<=[ ._])(?:Bölüm|Rozdział|Rozdz\.|Épisode)[ ._]?(?=\d)", "Chapter ", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new RegexReplace(@"(?<=[ ._])Act[ ]?(?=\d{1,3}(?:$|[ ]))", "Ch.", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new RegexReplace(@"(?<=[ ._]Ch)(?:\.[ ]|#)(?=\d)", ".", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new RegexReplace(@"(?<=[ ._]Ch(?:apter)?\.?[ ]?\d{1,4}),(?=\d(?![\d,]))", ".", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new RegexReplace(@"(?<=[ ._])(?-i:T)(?=\d{1,2}[a-d](?:$|[ ._(\[]))", "v", RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new RegexReplace(@"(?<=[\p{L})\]][ ]-[ ])(?<chapter>\d)(?=$|[ ]*[(\[])", "0${chapter}", RegexOptions.Compiled),

        new RegexReplace(@"(?<=\S)[ ](?:Season[ ]?\d{1,2}|(?-i:S)\d{1,2}|\((?-i:S)\d{1,2}\))(?=[ ]+(?:Ep(?:isode)?|Ch(?:apter)?)\b\.?[ ]?\d)", string.Empty, RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"(?<=\S[ ])(?<!\d{2}-\d{2}[ ])\(#(?<issue>\d{1,4})\)", "#${issue}", RegexOptions.Compiled),
        new RegexReplace(@"(?<=\p{L}),(?=[ ](?:Tome|Vol(?:ume)?|Chapter|Ch)\b\.?[ ]?\d)", string.Empty, RegexOptions.IgnoreCase | RegexOptions.Compiled),
        new RegexReplace(@"^\[(?<title>[^\]]+)\][ ](?=\d{1,4}$)", "${title} ", RegexOptions.Compiled),
        new RegexReplace(@"(?<=\S[ ][1-9]\d{0,3})(?<!(?:19|20)\d{2})[ ]-[ ](?=0\d{2}(?:-\d{3})?(?:$|[ ]*[(\[]))", " #", RegexOptions.Compiled),
        new RegexReplace(@"[ ]\((?<source>Digital[ ](?:19|20)\d{2})[ ](?<range>\d{1,4}-\d{1,4})(?:\+[^)]*)?\)", " ${range} (${source})", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"^#(?:(?<issue>-?\d{1,4})[ ](?<dash>-)[ ](?<end>\d{1,4})|(?<issue>-?\d{1,4}(?:\.\d{1,2})?(?:\.?[A-Z]{1,4})?|\.\d{1,2}|[A-Z]{1,8}|\d{0,4}[½¼¾]))[ ]-[ ](?<title>.+[ ]\((?:19|20)\d{2}\)[ ]" + VolumeNumber + ")" + DuplicateSuffixOrEnd, "${title} Issue ${issue}${dash}${end}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"(?<=\((?:19|20)\d{2}\)[ ])" + VolumeIssuePrefix + @"(?=" + DottedIssueLabel + @"\b(?!$|[ ]\(|[ ]-[ ]))", "Issue ", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(
            @"[ ](?<year>\((?:19|20)\d{2}\))[ ](?:" +
            VolumeIssuePrefix + @"(?:0*(?=[A-Z]+" + DuplicateSuffixOrEnd + @"|(?-i:[A-Z][a-z]{0,7})[ ]-[ ]\S)|(?=-?\d|[½¼¾]))|" +
            @"(?!(?:19|20)\d{2}(?:-|[ ]-[ ])\d{1,2}(?!\d))(?=\d{1,4}(?:-|[ ]-[ ])\d{1,4}" + DuplicateSuffixOrEnd + ")" +
            @"(?<!(?:(?<!\p{L})" + VolumeMarker + @"[-_. ]*\d|" + ChapterMarker + @"|#[ ]?\d)[^\\/]*))",
            " ${year} #",
            RegexOptions.IgnoreCase | RegexOptions.Compiled),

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

        new RegexReplace(@"\.(?<year>(?:19|20)\d{2})(?:-(?:19|20)\d{2})?\.Nr?o\.(?<issue>\d{1,4})(?!.*[-_. ](?:V(?:ol(?:ume)?)?|Ch(?:ap(?:ter)?)?|c)[-_. ]*\d)(?=(?:\..*)?\.COMIC(?:[.-]|$))", ".v${year}.#${issue}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"\.Vol\.(?<volume>\d{1,3})\.No\.(?<issue>\d{1,4})(?!.*[-_. ](?:V(?:ol(?:ume)?)?|Ch(?:ap(?:ter)?)?|c)[-_. ]*\d)(?=\..*\.COMIC(?:[.-]|$))", ".v${volume}.#${issue}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"\.No\.(?<issue>\d{1,4})(?!.*[-_. ](?:V(?:ol(?:ume)?)?|Ch(?:ap(?:ter)?)?|c)[-_. ]*\d)(?=\..*\.COMIC(?:[.-]|$)|\.(?:19|20)\d{2}\..*\.MANGA(?:[.-]|$))", ".#${issue}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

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
        new RegexReplace(@"^\((?:19|20)\d{2}-(?:0[1-9]|1[0-2])\)[ ]+-[ ]+(?<title>.+?)[ ]+-[ ]+v\d{1,2}[ ]+-[ ]+(?<issue>\d{3})[ ]+-[ ]+\d{3}(?=$|[ ])", "${title} #${issue}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"^\((?:19|20)\d{2}-(?:0[1-9]|1[0-2])\)[ ]+(?=\S)", string.Empty, RegexOptions.Compiled),

        new RegexReplace(@"^(?<title>(?:(?!" + ComicTitleBoundary + @").)+?)[ ]+(?!(?:19|20)\d{2}\()(?<issue>\d{1,4})(?=\((?:c2c|digital|(?:19|20)\d{2})\))", "${title} #${issue} ", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"^(?<title>(?:(?!,|" + ComicTitleBoundary + @").)+?),[ ]+(?:19|20)\d{2}-\d{2}-\d{2}[ ]+\(#?(?<issue>\d{1,4})\)", "${title} #${issue}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"^(?<title>(?:(?!" + ComicTitleBoundary + @").)+?)[ ]+vol\.?[ ]?(?<year>(?:19|20)\d{2})[ ]+(?:#(?<issue>\d{1,4})|(?<issue>\d{3}))(?=[ ]*\(|[ ]+(?:19|20)\d{2}$|$)", "${title} V${year} #${issue}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"^(?<title>(?:(?!" + ComicTitleBoundary + @").)+?)[ ]+vol\.?[ ]?(?<run>\d{1,2})[ ]+(?:#(?<issue>\d{1,4})|(?<issue>\d{3}))(?=[ ]*\(|[ ]+(?:19|20)\d{2}$|$)", "${title} V${run} #${issue}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"^(?<title>(?:(?!" + ComicTitleBoundary + @").)+?)[ ]+v(?<run>\d{1,2})[ ]+(?<issue>\d{3})[ ]+(?:19|20)\d{2}$", "${title} V${run} #${issue}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"^(?<title>(?:(?!" + ComicTitleBoundary + @").)+?)(?<![-–—~])(?<!(?:^|[-_. ])(?:V(?:ol(?:ume)?)?s?|Books?|Band|Bände|Bd|Tom[eo]s?|T(?:ome)?|Тома?|Ch(?:ap(?:ters?)?)?|Chapitres?|Ep(?:isode)?s?|Cap(?:[íi]tulo)?s?|Kap(?:itel)?|Глав[аы]|Part|#|Issues?|No)[-_. ]{0,3}(?:\d{1,4})?)(?<!(?:^|[_. ])[ci][-_. ]{0,3}(?:\d{1,4})?)(?<!-(?-i:[ciI])[-_. ]{0,3}(?:\d{1,4})?)(?:[ ]+#[ ]*|(?<![-–—~_. ])(?<!(?:^|[-_. ])(?:V(?:ol(?:ume)?)?s?|Books?|Band|Bände|Bd|Tom[eo]s?|T(?:ome)?|Тома?|Ch(?:ap(?:ters?)?)?|Chapitres?|Ep(?:isode)?s?|Cap(?:[íi]tulo)?s?|Kap(?:itel)?|Глав[аы]|Part|#|Issues?|No)[-_. ]{0,3}(?:\d{1,4})?)(?<!(?:^|[_. ])[ci][-_. ]{0,3}(?:\d{1,4})?)(?<!-(?-i:[ciI])[-_. ]{0,3}(?:\d{1,4})?)[ ]+)(?<issue>\d{1,4})[ ]+V(?<year>(?:19|20)\d{2})(?=[ ]*\(|$)", "${title} V${year} #${issue}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"^(?<title>(?:(?!" + ComicTitleBoundary + @").)+?)[ ]+-[ ]+(?:19|20)\d{2}[ ]+-[ ]+(?<issue>\d{1,4})(?=[ ]*[(\[]|$)", "${title} #${issue}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"^(?<title>(?:(?!" + ComicTitleBoundary + @").)+?)(?<![-–—~_. ])(?<!(?:^|[-_. ])(?:V(?:ol(?:ume)?)?s?|Books?|Band|Bände|Bd|Tom[eo]s?|T(?:ome)?|Тома?|Ch(?:ap(?:ters?)?)?|Chapitres?|Ep(?:isode)?s?|Cap(?:[íi]tulo)?s?|Kap(?:itel)?|Глав[аы]|Part|#|Issues?|No)[-_. ]{0,3}(?:\d{1,4})?)(?<!(?:^|[_. ])[ci][-_. ]{0,3}(?:\d{1,4})?)(?<!-(?-i:[ciI])[-_. ]{0,3}(?:\d{1,4})?)[ ]+(?<issue>\d{1,4})[ ]+[{\[(](?:19|20)\d{2}-\d{2}-\d{2}[\]})]", "${title} #${issue}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"^(?<title>(?:(?!" + ComicTitleBoundary + @").)+?)(?<![-–—~_. ])(?<!(?:^|[-_. ])(?:V(?:ol(?:ume)?)?s?|Books?|Band|Bände|Bd|Tom[eo]s?|T(?:ome)?|Тома?|Ch(?:ap(?:ters?)?)?|Chapitres?|Ep(?:isode)?s?|Cap(?:[íi]tulo)?s?|Kap(?:itel)?|Глав[аы]|Part|#|Issues?|No)[-_. ]{0,3}(?:\d{1,4})?)(?<!(?:^|[_. ])[ci][-_. ]{0,3}(?:\d{1,4})?)(?<!-(?-i:[ciI])[-_. ]{0,3}(?:\d{1,4})?)[ ]+(?<issue>\d{1,4})(?=[ ]+(?:\d{1,3}p[ ]|\((?:19|20)\d{2}-(?:0[1-9]|1[0-2])\)))", "${title} #${issue}", RegexOptions.IgnoreCase | RegexOptions.Compiled),

        new RegexReplace(@"^(?<title>(?:(?!" + ComicTitleBoundary + @").)+?)(?<![-–—~_. ])(?<!(?:^|[-_. ])(?:V(?:ol(?:ume)?)?s?|Books?|Band|Bände|Bd|Tom[eo]s?|T(?:ome)?|Тома?|Ch(?:ap(?:ters?)?)?|Chapitres?|Ep(?:isode)?s?|Cap(?:[íi]tulo)?s?|Kap(?:itel)?|Глав[аы]|Part|#|Issues?|No)[-_. ]{0,3}(?:\d{1,4})?)(?<!(?:^|[_. ])[ci][-_. ]{0,3}(?:\d{1,4})?)(?<!-(?-i:[ciI])[-_. ]{0,3}(?:\d{1,4})?)[ ]+(?<issue>\d{3})(?=[ ]+\((?:19|20)\d{2}\))", "${title} #${issue}", RegexOptions.IgnoreCase | RegexOptions.Compiled),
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
