using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.MediaFiles
{
    public interface IMarkdownTextConverter
    {
        string ToPlainText(string markdown);
    }

    public class MarkdownTextConverter : IMarkdownTextConverter
    {
        private const int EscapeOffset = 0xE000;

        private static readonly Regex EscapeRegex = new(@"\\([\\`*_{}\[\]()#+\-.!~>])", RegexOptions.Compiled);
        private static readonly Regex RuleRegex = new(@"^ {0,3}([-*_])( *\1){2,} *$", RegexOptions.Multiline | RegexOptions.Compiled);
        private static readonly Regex HeadingRegex = new(@"^ {0,3}#{1,6}[ \t]+", RegexOptions.Multiline | RegexOptions.Compiled);
        private static readonly Regex QuoteRegex = new(@"^ {0,3}>[ \t]?", RegexOptions.Multiline | RegexOptions.Compiled);
        private static readonly Regex BulletRegex = new(@"^([ \t]*)[*+-][ \t]+", RegexOptions.Multiline | RegexOptions.Compiled);
        private static readonly Regex ImageRegex = new(@"!\[[^\]]*\]\([^)]*\)", RegexOptions.Compiled);
        private static readonly Regex LinkRegex = new(@"\[([^\]]+)\]\([^)]*\)", RegexOptions.Compiled);
        private static readonly Regex AutoLinkRegex = new(@"<(https?://[^>\s]+)>", RegexOptions.Compiled);
        private static readonly Regex LineBreakTagRegex = new(@"<br\s*/?>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex HtmlTagRegex = new(@"<!--.*?-->|</?[a-zA-Z][^>]*>", RegexOptions.Singleline | RegexOptions.Compiled);
        private static readonly Regex CodeRegex = new(@"`([^`\n]+)`", RegexOptions.Compiled);
        private static readonly Regex StrongRegex = new(@"(\*\*|__)(?=\S)(.+?)(?<=\S)\1", RegexOptions.Compiled);
        private static readonly Regex StrikeRegex = new(@"~~(?=\S)(.+?)(?<=\S)~~", RegexOptions.Compiled);
        private static readonly Regex EmphasisRegex = new(@"(?<![\w*])([*_])(?=\S)(.+?)(?<=\S)\1(?![\w*])", RegexOptions.Compiled);
        private static readonly Regex SpaceRunRegex = new(@"[ \t]{2,}", RegexOptions.Compiled);
        private static readonly Regex TrailingSpaceRegex = new(@"[ \t]+$", RegexOptions.Multiline | RegexOptions.Compiled);
        private static readonly Regex BlankLinesRegex = new(@"\n{3,}", RegexOptions.Compiled);

        public string ToPlainText(string markdown)
        {
            if (markdown.IsNullOrWhiteSpace())
            {
                return null;
            }

            var text = markdown.Replace("\r\n", "\n").Replace('\r', '\n');

            text = EscapeRegex.Replace(text, m => ((char)(EscapeOffset + m.Groups[1].Value[0])).ToString());
            text = RuleRegex.Replace(text, string.Empty);
            text = HeadingRegex.Replace(text, string.Empty);
            text = QuoteRegex.Replace(text, string.Empty);
            text = BulletRegex.Replace(text, "$1- ");
            text = ImageRegex.Replace(text, string.Empty);
            text = LinkRegex.Replace(text, "$1");
            text = AutoLinkRegex.Replace(text, "$1");
            text = LineBreakTagRegex.Replace(text, "\n");
            text = HtmlTagRegex.Replace(text, string.Empty);
            text = CodeRegex.Replace(text, "$1");
            text = StrongRegex.Replace(text, "$2");
            text = StrikeRegex.Replace(text, "$1");
            text = EmphasisRegex.Replace(text, "$2");
            text = WebUtility.HtmlDecode(text);
            text = new string(text.Select(c => c >= EscapeOffset && c < EscapeOffset + 128 ? (char)(c - EscapeOffset) : c).ToArray());
            text = SpaceRunRegex.Replace(text, " ");
            text = TrailingSpaceRegex.Replace(text, string.Empty);
            text = BlankLinesRegex.Replace(text, "\n\n").Trim();

            return text.Length == 0 ? null : text;
        }
    }
}
