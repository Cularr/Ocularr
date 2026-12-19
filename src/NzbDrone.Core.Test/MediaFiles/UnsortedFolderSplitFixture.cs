using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Profiles.Editions;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class UnsortedFolderSplitFixture : CoreTest<UnsortedFolderScanner>
    {
        private readonly string _root = @"C:\Comics".AsOsAgnostic();
        private readonly string _unsorted = @"C:\Comics\.unsorted".AsOsAgnostic();
        private readonly Series _series1940 = new() { Title = "Series Title", Year = 1940 };
        private readonly Series _series2016 = new() { Title = "Series Title", Year = 2016 };
        private string _first;
        private string _other;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IImportSeriesMatchService>(Mocker.Resolve<ImportSeriesMatchService>());
            _first = Path.Combine(_unsorted, "Series Title (1940)", "Series Title 001 (1940).cbz");
            _other = Path.Combine(_unsorted, "Series Title (2016)", "Series Title 002 (2016) (Digital).cbz");

            Mocker.GetMock<IRootFolderService>().Setup(s => s.All()).Returns(new List<RootFolder> { new RootFolder { Path = _root, DefaultQualityProfileId = 1 } });
            Mocker.GetMock<IQualityProfileService>().Setup(s => s.Exists(1)).Returns(true);
            Mocker.GetMock<IEditionProfileService>().Setup(s => s.GetOrDefault(0)).Returns(new EditionProfile { Id = 1 });
            Mocker.GetMock<IConfigService>().SetupGet(s => s.PreferredMetadataLanguage).Returns(Language.English.Id);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(_root)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetDirectories(_root)).Returns(new[] { _unsorted });
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileGetLastWrite(It.IsAny<string>())).Returns(DateTime.UtcNow.AddHours(-1));
            Mocker.GetMock<IDiskScanService>().Setup(s => s.GetMediaFiles(_unsorted, true)).Returns(new[] { _first, _other });
            Mocker.GetMock<IDiskScanService>()
                  .Setup(s => s.FilterPaths(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<bool>()))
                  .Returns<string, IEnumerable<string>, bool>((_, f, _) => f.ToList());
            Mocker.GetMock<IFolderPresampleService>()
                  .Setup(s => s.SplitGroup(It.IsAny<string>(), It.IsAny<LocalSeriesGroup>(), It.IsAny<Language>()))
                  .Returns<string, LocalSeriesGroup, Language>((_, g, _) => new List<LocalSeriesGroup> { g });
        }

        private LocalSeriesGroup GivenLocalGroup()
        {
            var group = new LocalSeriesGroup("title:seriestitle", new List<LocalWorkEvidence>
            {
                new() { Path = _first, Year = 1940, FileInfo = Parser.Parser.ParsePath(_first) },
                new() { Path = _other, Year = 2016, FileInfo = Parser.Parser.ParsePath(_other) }
            });

            Mocker.GetMock<ISeriesIdentificationService>()
                  .Setup(s => s.Identify(It.IsAny<List<string>>(), It.IsAny<IdentificationConfig>()))
                  .Returns(new List<LocalSeriesGroup> { group });

            return group;
        }

        private void Decide(LocalSeriesGroup group, IdentificationDecision mixed)
        {
            var years = group.Files.Select(f => f.Year).Distinct().ToList();
            var series = years.Count == 1 && years[0] == 2016 ? _series2016 : _series1940;

            group.Candidate = new CandidateSeries(series)
            {
                MappedWorks = group.Files.ToDictionary(f => f.Path, f => new List<Work> { new Work { ReleaseDate = $"{series.Year}-06" } })
            };
            group.Decision = years.Count == 1 ? IdentificationDecision.Automatic : mixed;
        }

        private void GivenLibraryIdentification()
        {
            Mocker.GetMock<ISeriesIdentificationService>()
                  .Setup(s => s.Identify(It.IsAny<LocalSeriesGroup>(), It.IsAny<IdentificationConfig>()))
                  .Callback<LocalSeriesGroup, IdentificationConfig>((g, _) =>
                  {
                      if (g.Files.All(f => f.Year == 1940))
                      {
                          Decide(g, IdentificationDecision.Automatic);
                      }
                  });
        }

        [Test]
        public void should_list_one_row_per_series_found()
        {
            var group = GivenLocalGroup();
            var parts = new List<LocalSeriesGroup>
            {
                new("title:seriestitle~1940", group.Files.Take(1).ToList()) { Candidate = new CandidateSeries(_series1940) },
                new("title:seriestitle~2016", group.Files.Skip(1).ToList()) { Candidate = new CandidateSeries(_series2016) }
            };

            Mocker.GetMock<IFolderPresampleService>()
                  .Setup(s => s.SplitGroup(_unsorted, group, Language.English))
                  .Returns(parts);

            var items = Subject.GetLeftovers(_root);

            items.Select(i => (i.Name, i.GroupKey, i.Files.Single())).Should().BeEquivalentTo(new[]
            {
                ("Series Title (1940)", "title:seriestitle~1940", Path.Combine(".unsorted", "Series Title (1940)", "Series Title 001 (1940).cbz")),
                ("Series Title (2016)", "title:seriestitle~2016", Path.Combine(".unsorted", "Series Title (2016)", "Series Title 002 (2016) (Digital).cbz"))
            });
        }

        [Test]
        public void should_split_library_match_when_listing()
        {
            var group = GivenLocalGroup();
            Decide(group, IdentificationDecision.Automatic);
            GivenLibraryIdentification();

            var items = Subject.GetLeftovers(_root);

            items.Select(i => (i.Name, i.GroupKey)).Should().BeEquivalentTo(new[] { ("Series Title (1940)", "title:seriestitle~1940"), ("Series Title (2016)", "title:seriestitle~2016") });
        }

        [Test]
        public void should_add_each_series_found_by_background_scan()
        {
            GivenLocalGroup();

            Mocker.GetMock<IRemoteSeriesCandidateService>()
                  .Setup(s => s.Identify(It.IsAny<LocalSeriesGroup>(), It.IsAny<Language>(), It.IsAny<string>()))
                  .Callback<LocalSeriesGroup, Language, string>((g, _, _) => Decide(g, IdentificationDecision.Automatic));

            Subject.ScanAll();

            Mocker.GetMock<IAddSeriesService>().Verify(s => s.AddSeries(It.Is<Series>(n => n.Year == 1940 && n.AddOptions.UnsortedFiles.Single() == Path.Combine(".unsorted", "Series Title (1940)", "Series Title 001 (1940).cbz"))), Times.Once());
            Mocker.GetMock<IAddSeriesService>().Verify(s => s.AddSeries(It.Is<Series>(n => n.Year == 2016 && n.AddOptions.UnsortedFiles.Single() == Path.Combine(".unsorted", "Series Title (2016)", "Series Title 002 (2016) (Digital).cbz"))), Times.Once());
        }
    }
}
