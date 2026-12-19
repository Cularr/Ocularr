using System.Collections.Generic;
using System.IO;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Editions;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.DiskScanServiceTests
{
    [TestFixture]
    public class ScanWithoutSeriesFolderFixture : CoreTest<DiskScanService>
    {
        [Test]
        public void should_select_edition_of_unsorted_files_without_series_folder()
        {
            var rootFolder = @"C:\Test\Series".AsOsAgnostic();
            var japaneseVolume = new Work { Id = 1, SeriesId = 1, Kind = WorkKind.Volume, Number = 1 };
            var englishVolume = new Work { Id = 2, SeriesId = 1, Kind = WorkKind.Volume, Number = 1 };
            var series = Builder<Series>.CreateNew()
                .With(s => s.Id = 1)
                .With(s => s.Path = Path.Combine(rootFolder, "Series Title"))
                .With(s => s.SelectedCollectionId = 1)
                .With(s => s.AddOptions = new AddSeriesOptions { Monitor = MonitorTypes.All, UnsortedFiles = new List<string> { "Series Title v01.cbz" } })
                .Build();
            var seriesWorks = new SeriesWorks
            {
                Works = new List<Work> { japaneseVolume, englishVolume },
                Collections = new List<WorkCollection>
                {
                    new() { Id = 1, Kind = WorkKind.Volume, Language = "ja" },
                    new() { Id = 2, Kind = WorkKind.Volume, Language = "en" }
                },
                Members = new List<WorkCollectionMember>
                {
                    new() { CollectionId = 1, WorkId = japaneseVolume.Id },
                    new() { CollectionId = 2, WorkId = englishVolume.Id }
                }
            };
            var unsorted = new LocalWork { Series = series, Works = new List<Work> { japaneseVolume }, Languages = new List<Language> { Language.English }, LanguageDetected = true };

            Mocker.GetMock<IRootFolderService>().Setup(s => s.GetBestRootFolderPath(It.IsAny<string>())).Returns(rootFolder);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(rootFolder)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetDirectories(rootFolder)).Returns(new[] { Path.Combine(rootFolder, "Other") });
            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetImportDecisions(It.IsAny<List<string>>(), It.IsAny<Series>(), false))
                  .Returns(new List<ImportDecision>());
            Mocker.GetMock<IUnsortedFileResolver>()
                  .Setup(s => s.GetImportDecisions(series, rootFolder, series.AddOptions.UnsortedFiles))
                  .Returns(new List<ImportDecision> { new ImportDecision(unsorted) });
            Mocker.GetMock<IWorkService>().Setup(s => s.GetSeriesWorks(1)).Returns(seriesWorks);
            Mocker.GetMock<IEditionProfileService>()
                  .Setup(s => s.GetOrDefault(It.IsAny<int>()))
                  .Returns(new EditionProfile { Items = new List<EditionProfileItem> { new(EditionProfileItemType.Ordering, "hierarchical") } });

            Mocker.SetConstant<IEditionSelectionService>(Mocker.Resolve<EditionSelectionService>());
            Mocker.SetConstant<IScanImportDecisionMaker>(Mocker.Resolve<ScanImportDecisionMaker>());

            Subject.Scan(series);

            series.SelectedCollectionId.Should().Be(2);
        }
    }
}
