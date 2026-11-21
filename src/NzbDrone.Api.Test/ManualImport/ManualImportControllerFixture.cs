using System.Collections.Generic;
using FluentAssertions;
using Microsoft.AspNetCore.Http.HttpResults;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.ChapterImport.Manual;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Test.Common;
using Ocularr.Api.V1.ManualImport;

namespace NzbDrone.Api.Test.ManualImport
{
    [TestFixture]
    public class ManualImportControllerFixture : TestBase<ManualImportController>
    {
        [Test]
        public void should_get_files_of_volume_by_work_id()
        {
            Mocker.GetMock<IManualImportService>()
                  .Setup(s => s.GetMediaFiles(1, 30))
                  .Returns(new List<ManualImportItem>());

            Subject.GetMediaFiles(null, 1, volumeWorkId: 30);

            Mocker.GetMock<IManualImportService>().Verify(v => v.GetMediaFiles(1, 30), Times.Once());
        }

        [Test]
        public void should_get_files_of_year_by_volume_number()
        {
            Mocker.GetMock<IManualImportService>()
                  .Setup(s => s.GetYearMediaFiles(1, 2025))
                  .Returns(new List<ManualImportItem>());

            Subject.GetMediaFiles(null, 1, volumeNumber: 2025);

            Mocker.GetMock<IManualImportService>().Verify(v => v.GetYearMediaFiles(1, 2025), Times.Once());
        }

        [Test]
        public void should_keep_parsed_quality_when_reprocessing_without_quality()
        {
            Mocker.GetMock<IManualImportService>()
                  .Setup(s => s.ReprocessItem(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int?>(), It.IsAny<List<int>>(), It.IsAny<string>(), It.IsAny<QualityModel>(), It.IsAny<List<Language>>(), It.IsAny<int>(), It.IsAny<ReleaseType>()))
                  .Returns(new ManualImportItem { Path = "file.cbz", Quality = new QualityModel(Quality.DigitalMQ), Languages = new List<Language> { Language.English }, Rejections = new List<ImportRejection>() });

            var result = Subject.ReprocessItems(new List<ManualImportReprocessResource>
            {
                new() { Path = "file.cbz", SeriesId = 1, Languages = new List<Language> { Language.Unknown } }
            });

            var items = (Ok<List<ManualImportResource>>)result.Result;
            items.Value[0].Quality.Quality.Should().Be(Quality.DigitalMQ);
        }
    }
}
