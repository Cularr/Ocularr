using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.IndexerSearchTests
{
    public class SearchDefinitionFixture : CoreTest<SingleChapterSearchCriteria>
    {
        [TestCase("Series Title's Other Series", "Series+Titles+Other+Series")]
        [TestCase("Series Title: The Other Series", "Series+Title+The+Other+Series")]
        [TestCase("Series Five-0", "Series+Five+0")]
        [TestCase("Series & Title", "Series+and+Title")]
        [TestCase("Series R.S.", "Series+RS")]
        [TestCase("Series Title And Ros\u00E9 Paint The Other Series", "Series+Title+And+Rose+Paint+The+Other+Series")]
        [TestCase("Series Title`s Other Series", "Series+Titles+Other+Series")]
        [TestCase("Series Title\u00b4s Other Series", "Series+Titles+Other+Series")]
        [TestCase("Series Title‘s Other Series", "Series+Titles+Other+Series")]
        [TestCase("Series Title’s Other Series", "Series+Titles+Other+Series")]
        public void should_replace_some_special_characters(string input, string expected)
        {
            Subject.SceneTitles = new List<string> { input };
            Subject.CleanSceneTitles.First().Should().Be(expected);
        }
    }
}
