using Dapper;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Indexers.Newznab;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.Indexers
{
    [TestFixture]
    public class IndexerRepositoryFixture : DbTest<IndexerRepository, IndexerDefinition>
    {
        private void GivenIndexers()
        {
            var indexers = Builder<IndexerDefinition>.CreateListOfSize(2)
                .All()
                .With(c => c.Id = 0)
                .With(c => c.Settings = new NewznabSettings())
                .TheFirst(1)
                .With(x => x.Name = "MyIndexer (Prowlarr)")
                .TheNext(1)
                .With(x => x.Name = "My Second Indexer (Prowlarr)")
                .BuildList();

            Subject.InsertMany(indexers);
        }

        [Test]
        public void should_finds_with_name()
        {
            GivenIndexers();
            var found = Subject.FindByName("MyIndexer (Prowlarr)");
            found.Should().NotBeNull();
            found.Name.Should().Be("MyIndexer (Prowlarr)");
            found.Id.Should().Be(1);
        }

        [Test]
        public void should_not_find_with_incorrect_case_name()
        {
            GivenIndexers();
            var found = Subject.FindByName("myindexer (prowlarr)");
            found.Should().BeNull();
        }

        [Test]
        public void should_skip_indexers_whose_settings_type_is_unknown()
        {
            GivenIndexers();

            using (var connection = Mocker.Resolve<IMainDatabase>().OpenConnection())
            {
                connection.Execute("UPDATE \"Indexers\" SET \"ConfigContract\" = 'RemovedPluginSettings' WHERE \"Id\" = 1");
            }

            Subject.All().Should().ContainSingle().Which.Name.Should().Be("My Second Indexer (Prowlarr)");
            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
