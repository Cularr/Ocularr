using System.Collections.Generic;
using System.Linq;
using System.Text;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.MediaInfo;
using UglyToad.PdfPig;

namespace NzbDrone.Core.Test.MediaFiles.MediaInfo
{
    [TestFixture]
    public class ComicPdfSafetyFixture
    {
        private static byte[] BuildPdf(string content, params string[] forms)
        {
            return BuildPdf(
                content,
                "<</XObject<<" + string.Concat(forms.Select((_, i) => $"/F{i} {5 + i} 0 R")) + ">>>>",
                forms.Select(f => $"<</Type/XObject/Subtype/Form/BBox[0 0 100 100]/Length {f.Length}>>\nstream\n{f}\nendstream"));
        }

        internal static byte[] BuildPdf(string content, string resources, IEnumerable<string> extraObjects, string mediaBox = "0 0 100 100")
        {
            var objects = new List<string>
            {
                "<</Type/Catalog/Pages 2 0 R>>",
                $"<</Type/Pages/Kids[3 0 R]/Count 1/Resources{resources}>>",
                $"<</Type/Page/Parent 2 0 R/MediaBox[{mediaBox}]/Contents 4 0 R>>",
                $"<</Length {content.Length}>>\nstream\n{content}\nendstream"
            };
            objects.AddRange(extraObjects);

            var pdf = new StringBuilder("%PDF-1.4\n");
            var offsets = new List<int>();

            for (var i = 0; i < objects.Count; i++)
            {
                offsets.Add(pdf.Length);
                pdf.Append($"{i + 1} 0 obj\n{objects[i]}\nendobj\n");
            }

            var xref = pdf.Length;
            pdf.Append($"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n");
            offsets.ForEach(o => pdf.Append($"{o:D10} 00000 n \n"));
            pdf.Append($"trailer\n<</Size {objects.Count + 1}/Root 1 0 R>>\nstartxref\n{xref}\n%%EOF\n");

            return Encoding.ASCII.GetBytes(pdf.ToString());
        }

        private static byte[] MaskPdf(string maskDictionaryExtra, params string[] more)
        {
            var objects = new List<string>
            {
                "<</Type/XObject/Subtype/Image/Width 10/Height 10/ColorSpace/DeviceRGB/BitsPerComponent 8/Filter/JPXDecode/SMask 6 0 R/Length 4>>\nstream\njunk\nendstream",
                $"<</Type/XObject/Subtype/Image/Width 10/Height 10/ColorSpace/DeviceGray/BitsPerComponent 1{maskDictionaryExtra}/Length 4>>\nstream\njunk\nendstream"
            };
            objects.AddRange(more);

            return BuildPdf("q 100 0 0 100 0 0 cm /Im Do Q", "<</XObject<</Im 5 0 R>>>>", objects);
        }

        private static string Stream(int length)
        {
            return $"<</Length {length}>>\nstream\n{new string('x', length)}\nendstream";
        }

        private static bool IsSafe(byte[] pdf)
        {
            using var document = PdfDocument.Open(pdf);
            return new ComicPdfSafety(new ComicPdfStreamDecoder(), new ComicPdfTokenizer()).IsDocumentSafe(document);
        }

        [Test]
        public void should_accept_balanced_graphics_states()
        {
            IsSafe(BuildPdf(string.Concat(Enumerable.Repeat("q Q\n", 500)))).Should().BeTrue();
        }

        [Test]
        public void should_reject_deep_graphics_states()
        {
            IsSafe(BuildPdf(string.Concat(Enumerable.Repeat("q\n", 500)))).Should().BeFalse();
        }

        [Test]
        public void should_not_be_fooled_by_commented_restores()
        {
            IsSafe(BuildPdf(string.Concat(Enumerable.Repeat("q %Q\n", 500)))).Should().BeFalse();
        }

        [Test]
        public void should_ignore_operators_inside_strings()
        {
            IsSafe(BuildPdf("BT (" + string.Concat(Enumerable.Repeat("q ", 500)) + ") Tj ET")).Should().BeTrue();
        }

        [Test]
        public void should_reject_nested_form_amplification()
        {
            var forms = Enumerable.Range(0, 8)
                .Select(i => i == 7 ? string.Concat(Enumerable.Repeat("0 0 m ", 1000)) : string.Concat(Enumerable.Repeat($"/F{i + 1} Do ", 10)))
                .ToArray();

            IsSafe(BuildPdf("/F0 Do", forms)).Should().BeFalse();
        }

        [Test]
        public void should_reject_recursive_forms()
        {
            IsSafe(BuildPdf("/F0 Do", "/F0 Do")).Should().BeFalse();
        }

        [Test]
        public void should_follow_escaped_form_names()
        {
            var forms = Enumerable.Range(0, 8)
                .Select(i => i == 7 ? string.Concat(Enumerable.Repeat("0 0 m ", 1000)) : string.Concat(Enumerable.Repeat($"/#46{i + 1} Do ", 10)))
                .ToArray();

            IsSafe(BuildPdf("/#460 Do", forms)).Should().BeFalse();
        }

        [Test]
        public void should_reject_deeply_nested_operands()
        {
            IsSafe(BuildPdf(new string('[', 5000) + new string(']', 5000) + " pop")).Should().BeFalse();
        }

        [Test]
        public void should_count_text_shown_through_repeated_forms()
        {
            var forms = new[]
            {
                string.Concat(Enumerable.Repeat("/F1 Do ", 1000)),
                "BT (" + new string('x', 2000) + ") Tj ET"
            };

            IsSafe(BuildPdf("/F0 Do", forms)).Should().BeFalse();
        }

        [Test]
        public void should_accept_jbig2_soft_mask()
        {
            IsSafe(MaskPdf("/Filter/JBIG2Decode")).Should().BeTrue();
        }

        [Test]
        public void should_accept_jbig2_soft_mask_with_globals()
        {
            IsSafe(MaskPdf("/Filter/JBIG2Decode/DecodeParms<</JBIG2Globals 7 0 R>>", Stream(4))).Should().BeTrue();
        }

        [Test]
        public void should_reject_oversized_jbig2_globals()
        {
            IsSafe(MaskPdf("/Filter/JBIG2Decode/DecodeParms<</JBIG2Globals 7 0 R>>", Stream((1024 * 1024) + 1))).Should().BeFalse();
        }

        [Test]
        public void should_reject_jbig2_globals_that_are_not_a_stream()
        {
            IsSafe(MaskPdf("/Filter/JBIG2Decode/DecodeParms<</JBIG2Globals 7 0 R>>", "<<>>")).Should().BeFalse();
        }

        [Test]
        public void should_reject_soft_mask_filter_chain()
        {
            IsSafe(MaskPdf("/Filter[/ASCIIHexDecode/JBIG2Decode]")).Should().BeFalse();
        }

        [TestCase("LZWDecode")]
        [TestCase("RunLengthDecode")]
        [TestCase("CCITTFaxDecode")]
        [TestCase("Crypt")]
        public void should_reject_decodable_soft_mask_filters(string filter)
        {
            IsSafe(MaskPdf($"/Filter/{filter}")).Should().BeFalse();
        }
    }
}
