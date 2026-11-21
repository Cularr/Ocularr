using System;
using System.Collections.Generic;
using System.Linq;
using UglyToad.PdfPig.Tokens;

namespace NzbDrone.Core.MediaFiles.MediaInfo
{
    public enum ComicPdfFilterKind
    {
        Ascii85,
        AsciiHex,
        Flate,
        Opaque,
        Rejected
    }

    public static class ComicPdfFilter
    {
        public static ComicPdfFilterKind Classify(IToken filter)
        {
            return filter switch
            {
                NameToken { Data: "FlateDecode" or "Fl" } => ComicPdfFilterKind.Flate,
                NameToken { Data: "ASCII85Decode" or "A85" } => ComicPdfFilterKind.Ascii85,
                NameToken { Data: "ASCIIHexDecode" or "AHx" } => ComicPdfFilterKind.AsciiHex,
                NameToken { Data: "DCTDecode" or "DCT" or "JPXDecode" or "JBIG2Decode" } => ComicPdfFilterKind.Opaque,
                _ => ComicPdfFilterKind.Rejected
            };
        }

        public static List<IToken> GetFilters(DictionaryToken dictionary, Func<IToken, IToken> resolve = null)
        {
            if (!dictionary.TryGet(NameToken.Filter, out var filter))
            {
                return [];
            }

            filter = resolve?.Invoke(filter) ?? filter;

            return filter is ArrayToken array ? array.Data.ToList() : [filter];
        }
    }
}
