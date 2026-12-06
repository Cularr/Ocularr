using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.RootFolders;
using NzbDrone.Test.Common;
using Ocularr.Api.V1.Series;

namespace NzbDrone.Api.Test.Series
{
    [TestFixture]
    public class SeriesImportControllerFixture : TestBase<SeriesImportController>
    {
        private readonly Guid _foreignId = new("00000000-0000-0000-0000-000000000001");
        private readonly string _root = "/comics".AsOsAgnostic();

        private SeriesResource Resource(params string[] unsortedFiles)
        {
            return new SeriesResource
            {
                ForeignSeriesId = _foreignId,
                Title = "Series Title",
                Path = "/comics/Series Title".AsOsAgnostic(),
                AddOptions = new AddSeriesOptions { UnsortedFiles = unsortedFiles.ToList() }
            };
        }

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IAddSeriesService>()
                  .Setup(s => s.AddSeries(It.IsAny<List<NzbDrone.Core.Comic.Series>>(), true))
                  .Returns<List<NzbDrone.Core.Comic.Series>, bool>((s, _) => new AddSeriesResult { Added = s });
            Mocker.GetMock<IRootFolderService>().Setup(s => s.GetBestRootFolderPath(It.IsAny<string>())).Returns(_root);
        }

        [Test]
        public void should_add_new_series_with_unsorted_files()
        {
            Subject.Import(new List<SeriesResource> { Resource(".unsorted/Series Title 001.cbz".AsOsAgnostic()) });

            Mocker.GetMock<IAddSeriesService>()
                  .Verify(s => s.AddSeries(It.Is<List<NzbDrone.Core.Comic.Series>>(l => l.Single().AddOptions.UnsortedFiles.Single() == ".unsorted/Series Title 001.cbz".AsOsAgnostic()), true), Times.Once());
        }

        [Test]
        public void should_import_unsorted_files_into_existing_series()
        {
            var existing = new NzbDrone.Core.Comic.Series { Id = 3, ForeignSeriesId = _foreignId, Title = "Series Title", Path = "/other/Series Title".AsOsAgnostic() };
            Mocker.GetMock<ISeriesService>().Setup(s => s.FindByForeignSeriesId(_foreignId)).Returns(existing);

            var result = Subject.Import(new List<SeriesResource> { Resource(".unsorted/Series Title 001.cbz".AsOsAgnostic(), "Series Title/Series Title 002.cbz".AsOsAgnostic()) });

            Mocker.GetMock<IUnsortedFolderScanner>().Verify(s => s.ImportFiles(existing, _root, It.Is<List<string>>(l => l.Count == 2)), Times.Once());
            Mocker.GetMock<IAddSeriesService>().Verify(s => s.AddSeries(It.Is<List<NzbDrone.Core.Comic.Series>>(l => l.Any()), It.IsAny<bool>()), Times.Never());
            result.Value.Single().Id.Should().Be(3);
        }

        [Test]
        public void should_still_refuse_existing_series_without_unsorted_files()
        {
            Mocker.GetMock<ISeriesService>().Setup(s => s.FindByForeignSeriesId(_foreignId)).Returns(new NzbDrone.Core.Comic.Series { Id = 3, ForeignSeriesId = _foreignId });

            Subject.Import(new List<SeriesResource> { Resource() });

            Mocker.GetMock<IAddSeriesService>().Verify(s => s.AddSeries(It.Is<List<NzbDrone.Core.Comic.Series>>(l => l.Count == 1), true), Times.Once());
            Mocker.GetMock<IUnsortedFolderScanner>().Verify(s => s.ImportFiles(It.IsAny<NzbDrone.Core.Comic.Series>(), It.IsAny<string>(), It.IsAny<List<string>>()), Times.Never());
        }

        [Test]
        public void should_add_other_rows_and_return_refused_paths()
        {
            Mocker.GetMock<IAddSeriesService>()
                  .Setup(s => s.AddSeries(It.IsAny<List<NzbDrone.Core.Comic.Series>>(), true))
                  .Returns<List<NzbDrone.Core.Comic.Series>, bool>((s, _) => new AddSeriesResult
                  {
                      Added = s.Take(1).ToList(),
                      Refused = new List<ValidationFailure> { new ValidationFailure("Path", "Path '/comics/Other Series' is already configured for another series") }
                  });

            Assert.Throws<ValidationException>(() => Subject.Import(new List<SeriesResource> { Resource(), Resource() }))
                  .Errors.Should().ContainSingle(e => e.ErrorMessage == "Path '/comics/Other Series' is already configured for another series");

            Mocker.GetMock<IAddSeriesService>().Verify(s => s.AddSeries(It.Is<List<NzbDrone.Core.Comic.Series>>(l => l.Count == 2), true), Times.Once());
        }
    }
}
