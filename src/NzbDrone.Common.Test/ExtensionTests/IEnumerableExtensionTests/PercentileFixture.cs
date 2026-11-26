using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Common.Test.ExtensionTests.IEnumerableExtensionTests
{
    [TestFixture]
    public class PercentileFixture
    {
        [TestCase(new[] { 7 }, 7)]
        [TestCase(new[] { 1, 2, 3 }, 2)]
        [TestCase(new[] { 1, 2, 3, 4 }, 2)]
        [TestCase(new[] { 10, 20, 30, 40, 50, 60 }, 30)]
        public void should_take_lower_median_of_sorted_values(int[] values, int expected)
        {
            new List<int>(values).Median().Should().Be(expected);
        }

        [TestCase(1, 4, 3)]
        [TestCase(3, 4, 7)]
        [TestCase(0, 1, 1)]
        [TestCase(1, 1, 9)]
        public void should_take_lower_percentile_of_sorted_values(int numerator, int denominator, int expected)
        {
            new List<int> { 1, 2, 3, 4, 5, 6, 7, 8, 9 }.Percentile(numerator, denominator).Should().Be(expected);
        }
    }
}
