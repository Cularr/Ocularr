using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Housekeeping.Housekeepers;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.Housekeeping.Housekeepers
{
    [TestFixture]
    public class CleanupOrphanedWorkFilesFixture : DbTest<CleanupOrphanedWorkFiles, WorkFile>
    {
        [Test]
        public void should_delete_orphaned_work_files()
        {
            var workFile = Builder<WorkFile>.CreateNew()
                .With(h => h.Languages = new List<Language> { Language.English })
                .With(h => h.Quality = new QualityModel())
                .BuildNew();

            Db.Insert(workFile);
            Subject.Clean();
            AllStoredModels.Should().BeEmpty();
        }

        [Test]
        public void should_delete_links_to_missing_works()
        {
            var workFile = Builder<WorkFile>.CreateNew()
                .With(h => h.Languages = new List<Language> { Language.English })
                .With(h => h.Quality = new QualityModel())
                .BuildNew();

            Db.Insert(workFile);
            Db.Insert(new WorkFileWork { WorkFileId = workFile.Id, WorkId = 999 });

            Subject.Clean();
            AllStoredModels.Should().BeEmpty();
            Db.All<WorkFileWork>().Should().BeEmpty();
        }

        [Test]
        public void should_delete_links_to_missing_work_files()
        {
            var work = Builder<Work>.CreateNew()
                .With(w => w.SeriesId = 1)
                .BuildNew();

            Db.Insert(work);
            Db.Insert(new WorkFileWork { WorkFileId = 99, WorkId = work.Id });

            Subject.Clean();
            Db.All<WorkFileWork>().Should().BeEmpty();
        }

        [Test]
        public void should_delete_links_to_works_no_longer_in_the_file_series()
        {
            var workFiles = Builder<WorkFile>.CreateListOfSize(2)
                .All()
                .With(h => h.Languages = new List<Language> { Language.English })
                .With(h => h.Quality = new QualityModel())
                .TheFirst(1)
                .With(h => h.SeriesId = 1)
                .TheNext(1)
                .With(h => h.SeriesId = 2)
                .BuildListOfNew();

            Db.InsertMany(workFiles);

            var work = Builder<Work>.CreateNew()
                .With(w => w.SeriesId = 2)
                .BuildNew();

            Db.Insert(work);

            Db.Insert(new WorkFileWork { WorkFileId = workFiles[0].Id, WorkId = work.Id });
            Db.Insert(new WorkFileWork { WorkFileId = workFiles[1].Id, WorkId = work.Id });

            Subject.Clean();
            AllStoredModels.Select(e => e.Id).Should().Equal(workFiles[1].Id);
            Db.All<WorkFileWork>().Select(e => e.WorkFileId).Should().Equal(workFiles[1].Id);
        }

        [Test]
        public void should_not_delete_unorphaned_work_files()
        {
            var workFiles = Builder<WorkFile>.CreateListOfSize(2)
                .All()
                .With(h => h.Languages = new List<Language> { Language.English })
                .With(h => h.Quality = new QualityModel())
                .BuildListOfNew();

            Db.InsertMany(workFiles);

            var work = Builder<Work>.CreateNew()
                .BuildNew();

            Db.Insert(work);

            Db.Insert(new WorkFileWork { WorkFileId = workFiles.First().Id, WorkId = work.Id });

            Subject.Clean();
            AllStoredModels.Should().HaveCount(1);
            AllStoredModels.Should().Contain(e => e.Id == workFiles.First().Id);
        }
    }
}
