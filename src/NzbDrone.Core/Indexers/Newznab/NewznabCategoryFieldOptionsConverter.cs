using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Annotations;

namespace NzbDrone.Core.Indexers.Newznab
{
    public static class NewznabCategoryFieldOptionsConverter
    {
        public static List<FieldSelectOption<int>> GetFieldSelectOptions(List<NewznabCategory> categories)
        {
            // Categories not relevant for Ocularr
            var ignoreCategories = new[] { 1000, 3000, 4000 };

            // And maybe relevant for specific users
            var unimportantCategories = new[] { 0, 2000, 6000 };

            var result = new List<FieldSelectOption<int>>();

            if (categories == null)
            {
                // Fetching categories failed, use default Newznab categories
                categories = new List<NewznabCategory>();
                categories.Add(new NewznabCategory
                {
                    Id = 7000,
                    Name = "Books",
                    Subcategories = new List<NewznabCategory>
                    {
                        new NewznabCategory { Id = 7010, Name = "Mags" },
                        new NewznabCategory { Id = 7020, Name = "EBook" },
                        new NewznabCategory { Id = 7030, Name = "Comics" },
                        new NewznabCategory { Id = 7040, Name = "Technical" },
                        new NewznabCategory { Id = 7050, Name = "Other" },
                        new NewznabCategory { Id = 7060, Name = "Foreign" }
                    }
                });
            }

            foreach (var category in categories.Where(cat => !ignoreCategories.Contains(cat.Id)).OrderBy(cat => unimportantCategories.Contains(cat.Id)).ThenBy(cat => cat.Id))
            {
                result.Add(new FieldSelectOption<int>
                {
                    Value = category.Id,
                    Name = category.Name,
                    Hint = $"({category.Id})"
                });

                if (category.Subcategories != null)
                {
                    foreach (var subcat in category.Subcategories.OrderBy(cat => cat.Id))
                    {
                        result.Add(new FieldSelectOption<int>
                        {
                            Value = subcat.Id,
                            Name = subcat.Name,
                            Hint = $"({subcat.Id})",
                            ParentValue = category.Id
                        });
                    }
                }
            }

            return result;
        }
    }
}
