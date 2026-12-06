using System;
using System.Collections.Generic;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Commands;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.DiskScanServiceTests
{
    [TestFixture]
    public class RescanUnsortedFixture : CoreTest<DiskScanService>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant(new Lazy<IUnsortedFolderScanner>(() => Mocker.GetMock<IUnsortedFolderScanner>().Object));
            Mocker.GetMock<ISeriesService>().Setup(s => s.GetAllSeries()).Returns(new List<Series>());
            Mocker.GetMock<ISeriesService>().Setup(s => s.GetSeries(1)).Returns(new Series { Id = 1, Path = "/comics/Series Title" });
        }

        [Test]
        public void should_read_unsorted_folders_after_rescanning_all_series()
        {
            Subject.Execute(new RescanSeriesCommand());

            Mocker.GetMock<IUnsortedFolderScanner>().Verify(s => s.ScanAll(), Times.Once());
        }

        [Test]
        public void should_not_read_unsorted_folders_when_rescanning_one_series()
        {
            Subject.Execute(new RescanSeriesCommand(1));

            ExceptionVerification.ExpectedWarns(1);
            Mocker.GetMock<IUnsortedFolderScanner>().Verify(s => s.ScanAll(), Times.Never());
        }
    }
}
