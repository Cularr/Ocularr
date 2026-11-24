using System;
using System.Collections.Generic;
using System.Text;

namespace NzbDrone.Core.MediaFiles.MediaInfo
{
    public interface IComicPdfTokenizer
    {
        PdfTokenization Tokenize(byte[] content);
    }

    public class ComicPdfTokenizer : IComicPdfTokenizer
    {
        public const int MaxOperations = 100_000;
        public const int MaxStateDepth = 128;
        private const int MaxOperandNesting = 64;

        public PdfTokenization Tokenize(byte[] content)
        {
            var invocations = new List<string>();
            string lastName = null;
            long tokens = 0;
            var depth = 0;
            var nesting = 0;
            var i = 0;

            while (i < content.Length)
            {
                var b = content[i];

                if (IsWhitespace(b))
                {
                    i++;
                }
                else if (b == '%')
                {
                    while (i < content.Length && content[i] != '\n' && content[i] != '\r')
                    {
                        i++;
                    }
                }
                else if (b == '(')
                {
                    var end = SkipString(content, i);
                    tokens += end - i;
                    i = end;
                }
                else if ((b == '<' && i + 1 < content.Length && content[i + 1] == '<') || b == '[')
                {
                    if (++nesting > MaxOperandNesting)
                    {
                        return new PdfTokenization(-1, null);
                    }

                    i += b == '[' ? 1 : 2;
                }
                else if ((b == '>' && i + 1 < content.Length && content[i + 1] == '>') || b == ']')
                {
                    nesting = Math.Max(nesting - 1, 0);
                    i += b == ']' ? 1 : 2;
                }
                else if (b == '<')
                {
                    var start = i;

                    while (i < content.Length && content[i] != '>')
                    {
                        i++;
                    }

                    tokens += (i - start) / 2;
                    i++;
                }
                else if (b is (byte)'{' or (byte)'}' or (byte)')' or (byte)'>')
                {
                    i++;
                }
                else
                {
                    var start = i;
                    i++;

                    while (i < content.Length && !IsWhitespace(content[i]) && !IsDelimiter(content[i]))
                    {
                        i++;
                    }

                    var token = System.Text.Encoding.ASCII.GetString(content, start, i - start);
                    tokens++;

                    switch (token)
                    {
                        case "q":
                            if (++depth > MaxStateDepth)
                            {
                                return new PdfTokenization(-1, null);
                            }

                            break;
                        case "Q":
                            depth = Math.Max(depth - 1, 0);
                            break;
                        case "Do" when lastName != null:
                            invocations.Add(lastName);
                            break;
                        case "ID":
                            i = SkipInlineImage(content, i);
                            break;
                    }

                    lastName = token.StartsWith('/') ? DecodeName(token[1..]) : null;
                }
            }

            return new PdfTokenization(tokens, invocations);
        }

        private static string DecodeName(string name)
        {
            var decoded = new StringBuilder(name.Length);

            for (var i = 0; i < name.Length; i++)
            {
                if (name[i] == '#' && i + 2 < name.Length && Uri.IsHexDigit(name[i + 1]) && Uri.IsHexDigit(name[i + 2]))
                {
                    decoded.Append((char)Convert.ToByte(name.Substring(i + 1, 2), 16));
                    i += 2;
                }
                else
                {
                    decoded.Append(name[i]);
                }
            }

            return decoded.ToString();
        }

        private static int SkipString(byte[] content, int i)
        {
            var nesting = 0;

            for (; i < content.Length; i++)
            {
                switch (content[i])
                {
                    case (byte)'\\':
                        i++;
                        break;
                    case (byte)'(':
                        nesting++;
                        break;
                    case (byte)')' when --nesting == 0:
                        return i + 1;
                }
            }

            return i;
        }

        private static int SkipInlineImage(byte[] content, int i)
        {
            for (i++; i + 2 < content.Length; i++)
            {
                if (IsWhitespace(content[i - 1]) && content[i] == 'E' && content[i + 1] == 'I' && (i + 2 == content.Length || IsWhitespace(content[i + 2]) || IsDelimiter(content[i + 2])))
                {
                    return i + 2;
                }
            }

            return content.Length;
        }

        private static bool IsWhitespace(byte b)
        {
            return b is (byte)' ' or (byte)'\n' or (byte)'\r' or (byte)'\t' or (byte)'\f' or 0;
        }

        private static bool IsDelimiter(byte b)
        {
            return b is (byte)'(' or (byte)')' or (byte)'<' or (byte)'>' or (byte)'[' or (byte)']' or (byte)'{' or (byte)'}' or (byte)'/' or (byte)'%';
        }
    }
}
