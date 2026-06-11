using System.Collections.Generic;
using FluentAssertions;
using FluentValidation;
using NUnit.Framework;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.Languages;
using Ocularr.Api.V5.ImportLists;

namespace NzbDrone.Api.Test.ImportLists
{
    [TestFixture]
    public class ImportListBulkResourceMapperFixture
    {
        private static List<ImportListDefinition> GivenDefinitions()
        {
            return new List<ImportListDefinition> { new ImportListDefinition { Id = 1, Language = Language.English } };
        }

        [Test]
        public void should_reject_unknown_language()
        {
            var definitions = GivenDefinitions();
            var resource = new ImportListBulkResource { Ids = new List<int> { 1 }, Language = new Language { Id = 999, Name = "Invalid" } };

            Assert.Throws<ValidationException>(() => new ImportListBulkResourceMapper().UpdateModel(resource, definitions));

            definitions[0].Language.Should().Be(Language.English);
        }

        [Test]
        public void should_apply_known_language()
        {
            var resource = new ImportListBulkResource { Ids = new List<int> { 1 }, Language = Language.German };

            new ImportListBulkResourceMapper().UpdateModel(resource, GivenDefinitions())[0].Language.Should().Be(Language.German);
        }

        [Test]
        public void should_keep_language_when_not_supplied()
        {
            var resource = new ImportListBulkResource { Ids = new List<int> { 1 } };

            new ImportListBulkResourceMapper().UpdateModel(resource, GivenDefinitions())[0].Language.Should().Be(Language.English);
        }
    }
}
