using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;
using Ocularr.Api.V1.Works;

namespace NzbDrone.Api.Test.Works
{
    [TestFixture]
    public class WorkControllerSharedFilesFixture : TestBase<WorkController>
    {
        private Work _work;

        [SetUp]
        public void Setup()
        {
            _work = new Work { Id = 809, SeriesId = 2, FileState = WorkFileState.Direct };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(It.IsAny<int>()))
                  .Returns(new SeriesWorks());

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksBySeries(2))
                  .Returns(new List<Work> { _work });

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorkLinks(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<WorkLink> { new() { WorkId = 809, SeriesId = 1 }, new() { WorkId = 809, SeriesId = 2 } });

            var profile = new LazyLoaded<QualityProfile>(new QualityProfile());
            var series = new List<NzbDrone.Core.Comic.Series>
            {
                new() { Id = 1, Title = "Series Title", Path = "/manga/Series Title", QualityProfile = profile },
                new() { Id = 2, Title = "Weekly Series Title Magazine", Path = "/manga/Weekly Series Title Magazine", QualityProfile = profile }
            };

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(It.IsAny<int>()))
                  .Returns<int>(id => series.Single(s => s.Id == id));

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(It.IsAny<IEnumerable<int>>()))
                  .Returns<IEnumerable<int>>(ids => series.Where(s => ids.Contains(s.Id)).ToList());
        }

        private void GivenFiles(params WorkFile[] files)
        {
            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesGroupedByWork(It.IsAny<List<int>>()))
                  .Returns(files.ToLookup(_ => _work.Id));
        }

        private WorkResource Get()
        {
            var result = Subject.GetWorks(2, null, new List<int>(), null, [WorkSubresource.WorkFile]).Result as Microsoft.AspNetCore.Http.HttpResults.Ok<List<WorkResource>>;

            return result.Value.Single();
        }

        [Test]
        public void should_map_a_file_of_another_series_with_its_own_path()
        {
            GivenFiles(new WorkFile { Id = 10, SeriesId = 1, RelativePath = "Series Title 823.cbz" });

            var resource = Get();

            resource.WorkFileIds.Should().Equal(10);
            resource.WorkFiles.Single().Path.Should().Be(Path.Combine("/manga/Series Title", "Series Title 823.cbz"));
        }

        [Test]
        public void should_only_list_own_files_when_the_series_has_one()
        {
            GivenFiles(new WorkFile { Id = 10, SeriesId = 1, RelativePath = "Series Title 823.cbz" },
                       new WorkFile { Id = 11, SeriesId = 2, RelativePath = "WSTM 823.cbz" });

            var resource = Get();

            resource.WorkFileIds.Should().Equal(11);
            resource.WorkFiles.Single().Path.Should().Be(Path.Combine("/manga/Weekly Series Title Magazine", "WSTM 823.cbz"));
        }
    }
}
