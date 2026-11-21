using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.MediaInfo;
using UglyToad.PdfPig.Tokens;

namespace NzbDrone.Core.Test.MediaFiles.MediaInfo
{
    [TestFixture]
    public class ComicPdfFilterFixture
    {
        private static DictionaryToken Dictionary(IToken filter)
        {
            return new DictionaryToken(new Dictionary<NameToken, IToken> { { NameToken.Filter, filter } });
        }

        [TestCase("FlateDecode", ComicPdfFilterKind.Flate)]
        [TestCase("Fl", ComicPdfFilterKind.Flate)]
        [TestCase("ASCII85Decode", ComicPdfFilterKind.Ascii85)]
        [TestCase("A85", ComicPdfFilterKind.Ascii85)]
        [TestCase("ASCIIHexDecode", ComicPdfFilterKind.AsciiHex)]
        [TestCase("AHx", ComicPdfFilterKind.AsciiHex)]
        [TestCase("DCTDecode", ComicPdfFilterKind.Opaque)]
        [TestCase("DCT", ComicPdfFilterKind.Opaque)]
        [TestCase("JPXDecode", ComicPdfFilterKind.Opaque)]
        [TestCase("JBIG2Decode", ComicPdfFilterKind.Opaque)]
        [TestCase("LZWDecode", ComicPdfFilterKind.Rejected)]
        [TestCase("LZW", ComicPdfFilterKind.Rejected)]
        [TestCase("RunLengthDecode", ComicPdfFilterKind.Rejected)]
        [TestCase("RL", ComicPdfFilterKind.Rejected)]
        [TestCase("CCITTFaxDecode", ComicPdfFilterKind.Rejected)]
        [TestCase("CCF", ComicPdfFilterKind.Rejected)]
        [TestCase("Crypt", ComicPdfFilterKind.Rejected)]
        [TestCase("flatedecode", ComicPdfFilterKind.Rejected)]
        public void should_classify_filter_name(string name, ComicPdfFilterKind expected)
        {
            ComicPdfFilter.Classify(NameToken.Create(name)).Should().Be(expected);
        }

        [Test]
        public void should_reject_filter_that_is_not_a_name()
        {
            ComicPdfFilter.Classify(new NumericToken(1)).Should().Be(ComicPdfFilterKind.Rejected);
        }

        [Test]
        public void should_return_no_filters_when_missing()
        {
            ComicPdfFilter.GetFilters(new DictionaryToken(new Dictionary<NameToken, IToken>())).Should().BeEmpty();
        }

        [Test]
        public void should_return_single_filter()
        {
            ComicPdfFilter.GetFilters(Dictionary(NameToken.Create("FlateDecode"))).Should().Equal(NameToken.Create("FlateDecode"));
        }

        [Test]
        public void should_return_filter_array_in_order()
        {
            var filters = new IToken[] { NameToken.Create("ASCII85Decode"), NameToken.Create("FlateDecode") };

            ComicPdfFilter.GetFilters(Dictionary(new ArrayToken(filters))).Should().Equal(filters);
        }

        [Test]
        public void should_resolve_filter_before_reading_it()
        {
            var filters = new IToken[] { NameToken.Create("FlateDecode") };

            ComicPdfFilter.GetFilters(Dictionary(NameToken.Create("Indirect")), _ => new ArrayToken(filters)).Should().Equal(filters);
        }
    }
}
