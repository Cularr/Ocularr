using System;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.Test.ComicTests
{
    [TestFixture]
    public class SeriesTitleNormalizerFixture
    {
        [TestCase("A to Z Series Title", "00000000-0000-0000-0000-000000281588", "to z series title")]
        public void should_normalize_title_of_former_precomputed_series(string title, string foreignSeriesId, string expected)
        {
            SeriesTitleNormalizer.Normalize(title, new Guid(foreignSeriesId)).Should().Be(expected);
        }

        [TestCase("2 Series Title", "2 series title")]
        [TestCase("Series Title (2009)", "series title 2009")]
        [TestCase("The Series Title (US)", "series title us")]
        [TestCase("The Series Title", "series title")]
        [TestCase("The Other Series", "other series")]
        [TestCase("The Series Title (2012)", "series title 2012")]
        [TestCase("Special Series Title", "special series title")]
        [TestCase("B.C.D. Series Title", "bcd series title")]
        [TestCase("B.J.D.P. -Series Title-", "bjdp series title")]
        [TestCase("B.E. The Series Title Blossoms", "be the series title blossoms")]
        [TestCase("B.Q. Series Title", "bq series title")]
        [TestCase("A-Series", "aseries")]
        [TestCase("The A-Series", "aseries")]
        [TestCase("And Series Title", "and series title")]
        public void should_normalize_title(string title, string expected)
        {
            SeriesTitleNormalizer.Normalize(title, Guid.Empty).Should().Be(expected);
        }
    }
}
