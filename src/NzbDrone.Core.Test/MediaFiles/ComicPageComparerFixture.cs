using System;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicPageComparerFixture : TestBase
    {
        [Test]
        public void should_sort_unpadded_page_numbers_by_value()
        {
            var pages = new[] { "p10.jpg", "p2.jpg", "p1.jpg", "p11.jpg", "p3.jpg" };

            pages.OrderBy(p => p, ComicPageComparer.Instance)
                 .Should().Equal("p1.jpg", "p2.jpg", "p3.jpg", "p10.jpg", "p11.jpg");
        }

        [Test]
        public void should_sort_by_folder_then_page()
        {
            var pages = new[] { "Chapter 10/1.jpg", "Chapter 2/10.jpg", "Chapter 2/9.jpg", "chapter 1/1.jpg" };

            pages.OrderBy(p => p, ComicPageComparer.Instance)
                 .Should().Equal("chapter 1/1.jpg", "Chapter 2/9.jpg", "Chapter 2/10.jpg", "Chapter 10/1.jpg");
        }

        [Test]
        public void should_keep_padded_pages_in_order()
        {
            var pages = new[] { "010.jpg", "002.jpg", "001.jpg", "100.jpg" };

            pages.OrderBy(p => p, ComicPageComparer.Instance)
                 .Should().Equal("001.jpg", "002.jpg", "010.jpg", "100.jpg");
        }

        [Test]
        public void should_order_numbers_longer_than_long()
        {
            ComicPageComparer.Instance.Compare("p99999999999999999999.jpg", "p100000000000000000000.jpg").Should().BeNegative();
        }

        [Test]
        public void should_order_equal_numbers_with_different_padding_consistently()
        {
            ComicPageComparer.Instance.Compare("p01.jpg", "p1.jpg").Should().Be(-ComicPageComparer.Instance.Compare("p1.jpg", "p01.jpg"));
            ComicPageComparer.Instance.Compare("p01.jpg", "p1.jpg").Should().NotBe(0);
        }

        [TestCase("2", "10", -1)]
        [TestCase("01", "1", 1)]
        [TestCase("a01", "a1", 1)]
        [TestCase("a1", "a01", -1)]
        [TestCase("A", "a", -1)]
        [TestCase("a", "A", 1)]
        [TestCase("x9", "xa", -1)]
        [TestCase("abc", "abc1", -1)]
        [TestCase("a/b", "a b", -1)]
        [TestCase("ch2/10", "ch10/1", -1)]
        [TestCase("99999999999999999999999", "100000000000000000000000", -1)]
        [TestCase("B.png", "b.PNG", -1)]
        [TestCase("7.jpeg", "007.jpeg", -1)]
        [TestCase("\U00010400" + "2", "\U00010428" + "1", -1)]
        [TestCase("\U00010428" + "a", "\U00010400" + "b", 1)]
        [TestCase("İ", "i", 1)]
        [TestCase("Ä", "ä", -1)]
        [TestCase("äb", "Äa", 1)]
        [TestCase("Zebra", "apple", 1)]
        [TestCase("Äb", "äa", -1)]
        [TestCase("İa", "ib", 1)]
        [TestCase("same", "same", 0)]
        [TestCase("a1b", "a01a", -1)]
        [TestCase("page1.png", "page.png", -1)]
        [TestCase("a_b", "aab", -1)]
        [TestCase("a\\b", "a b", -1)]
        [TestCase("ch2\\10.png", "ch10\\1.png", -1)]
        [TestCase("ch2\\10.png", "ch2/9.png", 1)]
        public void should_compare_names_like_colophonid(string left, string right, int sign)
        {
            Math.Sign(ComicPageComparer.Instance.Compare(left, right)).Should().Be(sign);
            Math.Sign(ComicPageComparer.Instance.Compare(right, left)).Should().Be(-sign);
        }

        [Test]
        public void should_order_colophonid_pages()
        {
            var pages = new[]
            {
                "1.png", "2.png", "7.jpeg", "007.jpeg", "10.png", "a1.png", "a01.png", "A2.jpg", "a10.webp", "anim.GIF", "B.png",
                "ch2/1.jpg", "ch2/9.jpg", "ch2/10.jpg", "ch10/1.jpg", "cover.bmp", "page/1.png", "page 1.png", "scan.TIF", "scan.tiff"
            };

            pages.Reverse().OrderBy(p => p, ComicPageComparer.Instance)
                 .Should().Equal(pages);
        }
    }
}
