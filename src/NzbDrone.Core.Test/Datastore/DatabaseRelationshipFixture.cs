using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.History;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.Datastore
{
    [TestFixture]
    public class DatabaseRelationshipFixture : DbTest
    {
        [SetUp]
        public void Setup()
        {
            AssertionOptions.AssertEquivalencyUsing(options =>
            {
                options.Using<DateTime>(ctx => ctx.Subject.Should().BeCloseTo(ctx.Expectation.ToUniversalTime(), TimeSpan.FromMilliseconds(20))).WhenTypeIs<DateTime>();
                options.Using<DateTime?>(ctx => ctx.Subject.Should().BeCloseTo(ctx.Expectation.Value.ToUniversalTime(), TimeSpan.FromMilliseconds(20))).WhenTypeIs<DateTime?>();
                return options;
            });
        }

        [Test]
        public void work_loads_linked_files()
        {
            var workFile = Builder<WorkFile>.CreateNew()
                .With(c => c.Languages = new List<Language> { Language.English })
                .With(c => c.Quality = new QualityModel())
                .BuildNew();

            Db.Insert(workFile);

            var work = Builder<Work>.CreateNew()
                                    .With(c => c.FileState = WorkFileState.Direct)
                                    .BuildNew();

            Db.Insert(work);
            Db.Insert(new WorkFileWork { WorkFileId = workFile.Id, WorkId = work.Id });

            var loadedWorkFile = Db.Single<Work>().WorkFiles.Value.Single();

            loadedWorkFile.Should().NotBeNull();
            loadedWorkFile.Should().BeEquivalentTo(workFile,
                options => options
                    .IncludingAllRuntimeProperties()
                    .Excluding(c => c.DateAdded)
                    .Excluding(c => c.Path)
                    .Excluding(c => c.Series)
                    .Excluding(c => c.Works));
        }

        [Test]
        public void should_load_no_files_for_unlinked_work()
        {
            var work = Builder<Work>.CreateNew()
                                    .With(c => c.FileState = WorkFileState.Missing)
                                    .BuildNew();

            Db.Insert(work);

            Db.Single<Work>().WorkFiles.Value.Should().BeEmpty();
        }

        [Test]
        public void embedded_document_as_json()
        {
            var quality = new QualityModel { Quality = Quality.HybridMQ, Revision = new Revision(version: 2) };

            var history = Builder<ChapterHistory>.CreateNew()
                .With(c => c.Languages = new List<Language> { Language.English })
                .With(c => c.Id = 0)
                .With(c => c.Quality = quality)
                .Build();

            Db.Insert(history);

            var loadedQuality = Db.Single<ChapterHistory>().Quality;
            loadedQuality.Should().Be(quality);
        }

        [Test]
        public void embedded_list_of_document_with_json()
        {
            var history = Builder<ChapterHistory>.CreateListOfSize(2)
                .All()
                .With(c => c.Id = 0)
                .With(c => c.Languages = new List<Language> { Language.English })
                .Build().ToList();

            history[0].Quality = new QualityModel(Quality.ScanHQ, new Revision(version: 2));
            history[1].Quality = new QualityModel(Quality.HybridMQ, new Revision(version: 2));

            Db.InsertMany(history);

            var returnedHistory = Db.All<ChapterHistory>();

            returnedHistory[0].Quality.Quality.Should().Be(Quality.ScanHQ);
        }
    }
}
