using System.Linq;
using Dapper;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore.Migration;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class import_exclusion_typeFixture : MigrationTest<import_exclusion_type>
    {
        [Test]
        public void should_alter_bakaid_column()
        {
            var db = WithDapperMigrationTestDb(c =>
            {
                c.Insert.IntoTable("ImportListExclusions").Row(new
                {
                    BakaId = "1",
                    Title = "Some Series"
                });
            });

            // Should be able to insert as int after migration
            db.Execute("INSERT INTO \"ImportListExclusions\" (\"BakaId\", \"Title\") VALUES (2, 'Some Other Series')");

            var exclusions = db.Query<ImportListExclusions192>("SELECT * FROM \"ImportListExclusions\"");

            exclusions.Should().HaveCount(2);
            exclusions.First().BakaId.Should().Be(1);
        }
    }

    public class ImportListExclusions192
    {
        public int Id { get; set; }
        public int BakaId { get; set; }
        public string Title { get; set; }
    }
}
