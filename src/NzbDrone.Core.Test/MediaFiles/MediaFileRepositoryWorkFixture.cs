using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class MediaFileRepositoryWorkFixture : DbTest<MediaFileRepository, WorkFile>
    {
        private Work _volume;
        private Work _chapter;

        [SetUp]
        public void Setup()
        {
            _volume = Db.Insert(new Work { SeriesId = 1, ForeignWorkId = Guid.NewGuid(), Kind = WorkKind.Volume, Number = 1m });
            _chapter = Db.Insert(new Work { SeriesId = 1, ForeignWorkId = Guid.NewGuid(), Kind = WorkKind.Chapter, Number = 7.5m });
        }

        private WorkFile GivenFile(int seriesId, params Work[] works)
        {
            var file = Builder<WorkFile>.CreateNew()
                .With(f => f.Id = 0)
                .With(f => f.SeriesId = seriesId)
                .With(f => f.Quality = new QualityModel(Quality.WebRipELQ))
                .With(f => f.Languages = new List<Language> { Language.English })
                .Build();

            Subject.Insert(file);

            foreach (var work in works)
            {
                Db.Insert(new WorkFileWork { WorkFileId = file.Id, WorkId = work.Id });
            }

            return file;
        }

        [Test]
        public void should_lazy_load_works_of_file()
        {
            var file = GivenFile(1, _volume, _chapter);

            var stored = Subject.Get(file.Id);

            stored.Works.Value.Select(w => w.Id).Should().BeEquivalentTo(new[] { _volume.Id, _chapter.Id });
            stored.Works.Value.Single(w => w.Kind == WorkKind.Chapter).Number.Should().Be(7.5m);
        }

        [Test]
        public void should_return_empty_works_for_unlinked_file()
        {
            var file = GivenFile(1);

            Subject.Get(file.Id).Works.Value.Should().BeEmpty();
        }

        [Test]
        public void should_get_files_by_work()
        {
            var volumeFile = GivenFile(1, _volume);
            var otherFile = GivenFile(1, _volume);
            GivenFile(1, _chapter);

            Subject.GetFilesByWork(_volume.Id).Select(f => f.Id).Should().BeEquivalentTo(new[] { volumeFile.Id, otherFile.Id });
        }

        [Test]
        public void should_get_files_by_series()
        {
            GivenFile(1, _volume);
            GivenFile(2);

            Subject.GetFilesBySeries(1).Should().ContainSingle();
        }

        [Test]
        public void should_get_files_with_their_work_ids()
        {
            var shared = GivenFile(1, _volume, _chapter);
            var volumeOnly = GivenFile(2, _volume);

            var files = Subject.GetFilesWithWorkIds(new List<int> { _volume.Id, _chapter.Id });

            files.Select(f => (f.WorkId, f.File.Id)).Should().BeEquivalentTo(new[] { (_volume.Id, shared.Id), (_chapter.Id, shared.Id), (_volume.Id, volumeOnly.Id) });
        }

        [Test]
        public void should_load_works_of_series_files_with_their_series_link()
        {
            Db.Insert(new WorkLink { SeriesId = 2, WorkId = _chapter.Id, Monitored = true, Added = DateTime.UtcNow });
            var file = GivenFile(1, _volume, _chapter);
            GivenFile(1);

            var files = Subject.GetFilesBySeries(1);

            files.Should().OnlyContain(f => f.Works.IsLoaded);
            files.Single(f => f.Id == file.Id).Works.Value.Select(w => w.Id).Should().BeEquivalentTo(new[] { _volume.Id, _chapter.Id });
            files.Single(f => f.Id == file.Id).Works.Value.Single(w => w.Id == _chapter.Id).Monitored.Should().BeFalse();
            files.Single(f => f.Id != file.Id).Works.Value.Should().BeEmpty();
        }
    }
}
