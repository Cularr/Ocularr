using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Indexers.Newznab;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.IndexerTests.NewznabTests
{
    public class NewznabCategoryFieldOptionsConverterFixture : CoreTest
    {
        [Test]
        public void should_offer_book_categories_when_categories_are_unknown()
        {
            var options = NewznabCategoryFieldOptionsConverter.GetFieldSelectOptions(null);

            options.Should().Contain(o => o.Value == 7030 && o.ParentValue == 7000);
            options.Should().NotContain(o => o.Value == 5000 || o.ParentValue == 5000);
        }

        [Test]
        public void should_offer_adult_categories_after_books()
        {
            var categories = new List<NewznabCategory>
            {
                new NewznabCategory { Id = 6000, Name = "XXX", Subcategories = new List<NewznabCategory>() },
                new NewznabCategory { Id = 7000, Name = "Books", Subcategories = new List<NewznabCategory>() }
            };

            var options = NewznabCategoryFieldOptionsConverter.GetFieldSelectOptions(categories);

            options.Select(o => o.Value).Should().Equal(7000, 6000);
        }
    }
}
