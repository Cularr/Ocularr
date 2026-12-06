using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Identification
{
    [TestFixture]
    public class DistanceFixture : TestBase
    {
        [Test]
        public void should_add_penalties_per_key()
        {
            var dist = new Distance();
            dist.Add("title", 1.0);
            dist.AddBool("publisher", false);
            dist.AddBool("publisher", true);

            dist.Penalties.Should().BeEquivalentTo(new Dictionary<string, List<double>>
            {
                { "title", new List<double> { 1.0 } },
                { "publisher", new List<double> { 0.0, 1.0 } }
            });
        }

        [TestCase(25, 100, 0.25)]
        [TestCase(10, 5, 1.0)]
        [TestCase(-5, 5, 0.0)]
        [TestCase(5, 0, 0.0)]
        public void should_clamp_ratio(double value, double target, double expected)
        {
            var dist = new Distance();
            dist.AddRatio("page_count", value, target);

            dist.Penalties["page_count"].Should().Equal(expected);
        }

        [TestCase("abcd", "bcde", 0.5)]
        [TestCase("", "bcd", 1.0)]
        [TestCase(null, "target", 1.0)]
        [TestCase("value", null, 1.0)]
        [TestCase(null, null, 0.0)]
        [TestCase("Séries Title ½", "seriestitle", 0.0)]
        public void should_compare_clean_strings(string value, string target, double expected)
        {
            Distance.StringDistance(value, target).Should().Be(expected);
        }

        [Test]
        public void should_weight_normalized_distance()
        {
            var dist = new Distance();
            dist.Add("title", 0.5);
            dist.Add("year", 0.25);
            dist.Add("year", 0.75);

            dist.MaxDistance().Should().Be(5.0);
            dist.RawDistance().Should().Be(2.5);
            dist.NormalizedDistance().Should().Be(0.5);
            dist.WeightedPenalty("title").Should().Be(1.5);
        }

        [Test]
        public void should_be_zero_without_penalties()
        {
            new Distance().NormalizedDistance().Should().Be(0);
        }
    }
}
