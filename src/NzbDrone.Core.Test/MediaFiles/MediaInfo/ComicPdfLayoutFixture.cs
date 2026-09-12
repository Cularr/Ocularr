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
    public class ComicPdfLayoutFixture
    {
        private static byte[] BuildPdf(string content, params string[] forms)
        {
            var objects = new List<string>
            {
                "<</Type/Catalog/Pages 2 0 R>>",
                "<</Type/Pages/Kids[3 0 R]/Count 1/Resources<</XObject<<" + string.Concat(forms.Select((_, i) => $"/F{i} {5 + i} 0 R")) + ">>>>>>",
                "<</Type/Page/Parent 2 0 R/MediaBox[0 0 100 100]/Contents 4 0 R>>",
                $"<</Length {content.Length}>>\nstream\n{content}\nendstream"
            };
            objects.AddRange(forms.Select(f => $"<</Type/XObject/Subtype/Form/BBox[0 0 100 100]/Length {f.Length}>>\nstream\n{f}\nendstream"));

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

        private static bool IsSafe(byte[] pdf)
        {
            using var document = PdfDocument.Open(pdf);
            return ComicPdfLayout.IsDocumentSafe(document);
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
    }
}
