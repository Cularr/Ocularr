using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.OrganizerTests.FileNameBuilderTests
{
    [TestFixture]
    public class EditionTokenFixture : CoreTest<FileNameBuilder>
    {
        private Series _series;
        private SeriesWorks _seriesWorks;
        private WorkCollection _japanese;
        private WorkCollection _german;
        private WorkFile _workFile;
        private NamingConfig _namingConfig;
        private int _nextId;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 1, Title = "Series Title", Ordering = Order.Hierarchical, Path = @"C:\Test\Series Title".AsOsAgnostic(), VolumeFolder = true };
            _seriesWorks = new SeriesWorks();
            _workFile = new WorkFile { Quality = new QualityModel(Quality.ScanMQ), ReleaseGroup = "OcularrTest" };
            _nextId = 0;

            _japanese = GivenEdition("ja", "Tankobon", WorkCollectionMedium.Paperback);
            _german = GivenEdition("de", "Deluxe Edition", WorkCollectionMedium.Hardcover);
            _series.SelectedCollectionId = _japanese.Id;

            _namingConfig = NamingConfig.Default;
            _namingConfig.RenameChapters = true;
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - v{volume:00}{ [Edition Language]}";
            _namingConfig.VolumeFolderFormat = "Volume {volume:00}{ (Edition Language)}";

            Mocker.GetMock<INamingConfigService>().Setup(c => c.GetConfig()).Returns(_namingConfig);

            Mocker.GetMock<IQualityDefinitionService>()
                  .Setup(v => v.Get(It.IsAny<Quality>()))
                  .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));

            Mocker.GetMock<ICustomFormatService>().Setup(v => v.All()).Returns(new List<CustomFormat>());

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(_series.Id))
                  .Returns(_seriesWorks);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetCollections(new List<int> { _series.Id }))
                  .Returns(_seriesWorks.Collections);

            Mocker.SetConstant<IWorkEditionService>(Mocker.Resolve<WorkEditionService>());
        }

        private WorkCollection GivenEdition(string language, string name, WorkCollectionMedium medium)
        {
            var edition = new WorkCollection { Id = ++_nextId, SeriesId = 1, Kind = WorkKind.Volume, Language = language, EditionName = name, Medium = medium };
            _seriesWorks.Collections.Add(edition);

            return edition;
        }

        private Work GivenWork(WorkKind kind, int number, WorkCollection edition, params Work[] children)
        {
            var work = new Work { Id = ++_nextId, SeriesId = 1, Kind = kind, Number = number, VolumeNumber = kind == WorkKind.Volume ? number : 1 };
            _seriesWorks.Works.Add(work);

            if (edition != null)
            {
                _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = edition.Id, WorkId = work.Id });
            }

            foreach (var child in children)
            {
                _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = work.Id, ChildWorkId = child.Id });
            }

            return work;
        }

        [Test]
        public void should_use_the_selected_edition()
        {
            var volume = GivenWork(WorkKind.Volume, 1, _japanese);
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - v{volume:00} - {Edition Name} - {Edition Language}";

            Subject.BuildFileName(new List<Work> { volume }, _series, _workFile).Should().Be("Series Title - v01 - Tankobon - Japanese");
        }

        [Test]
        public void should_use_the_edition_of_a_hidden_volume()
        {
            var volume = GivenWork(WorkKind.Volume, 1, _german);

            Subject.BuildFileName(new List<Work> { volume }, _series, _workFile).Should().Be("Series Title - v01 [German]");
        }

        [Test]
        public void should_put_the_same_volume_number_of_two_editions_into_two_folders()
        {
            var japanese = GivenWork(WorkKind.Volume, 1, _japanese);
            var german = GivenWork(WorkKind.Volume, 1, _german);

            var japanesePath = Subject.BuildFilePath(new List<Work> { japanese }, _series, _workFile, ".cbz");
            var germanPath = Subject.BuildFilePath(new List<Work> { german }, _series, _workFile, ".cbz");

            Path.GetDirectoryName(japanesePath).Should().Be(Path.Combine(_series.Path, "Volume 01 (Japanese)"));
            Path.GetDirectoryName(germanPath).Should().Be(Path.Combine(_series.Path, "Volume 01 (German)"));
        }

        [TestCase("Volume {volume:00} {Volume Title} ({Edition Language})", "Volume 01 German Volume Title (German)")]
        [TestCase("Volume {volume:00} {Volume Title}", "Volume 01 Japanese Volume Title")]
        public void should_take_the_volume_title_from_the_file_edition_only_with_edition_tokens(string format, string folder)
        {
            var japanese = GivenWork(WorkKind.Volume, 1, _japanese);
            japanese.Title = "Japanese Volume Title";
            japanese.InEdition = true;
            var german = GivenWork(WorkKind.Volume, 1, _german);
            german.Title = "German Volume Title";
            _namingConfig.VolumeFolderFormat = format;

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksBySeries(_series.Id))
                  .Returns(new List<Work> { japanese, german });

            var path = Subject.BuildFilePath(new List<Work> { german }, _series, _workFile, ".cbz");

            Path.GetDirectoryName(path).Should().Be(Path.Combine(_series.Path, folder));
        }

        [Test]
        public void should_take_the_selected_volume_title_for_a_chapter_of_the_chapter_list()
        {
            var chapterList = GivenEdition("ja", null, WorkCollectionMedium.Unknown);
            chapterList.Kind = WorkKind.Chapter;
            var chapter = GivenWork(WorkKind.Chapter, 5, chapterList);
            var volume = GivenWork(WorkKind.Volume, 1, _japanese, chapter);
            volume.Title = "Japanese Volume Title";
            volume.InEdition = true;
            _namingConfig.VolumeFolderFormat = "Volume {volume:00} {Volume Title}";

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksBySeries(_series.Id))
                  .Returns(new List<Work> { volume });

            var path = Subject.BuildFilePath(new List<Work> { chapter }, _series, _workFile, ".cbz");

            Path.GetDirectoryName(path).Should().Be(Path.Combine(_series.Path, "Volume 01 Japanese Volume Title"));
        }

        [Test]
        public void should_use_the_volume_edition_for_a_chapter_only_bound_to_it()
        {
            var chapter = GivenWork(WorkKind.Chapter, 5, null);
            GivenWork(WorkKind.Volume, 1, _german, chapter);

            Subject.BuildFileName(new List<Work> { chapter }, _series, _workFile).Should().Be("Series Title - v01 [German]");
        }

        [Test]
        public void should_leave_no_separators_without_an_edition()
        {
            var volume = GivenWork(WorkKind.Volume, 1, null);

            Subject.BuildFileName(new List<Work> { volume }, _series, _workFile).Should().Be("Series Title - v01");
            Subject.BuildFilePath(new List<Work> { volume }, _series, _workFile, ".cbz").Should().Be(Path.Combine(_series.Path, "Volume 01", "Series Title - v01.cbz"));
        }

        [Test]
        public void should_skip_an_empty_edition_folder_in_the_file_format()
        {
            _german.EditionName = null;
            var volume = GivenWork(WorkKind.Volume, 1, _german);
            _namingConfig.HierarchicalChapterFormat = "{Edition Name}/{Series Title} - v{volume:00}";

            Subject.BuildFileName(new List<Work> { volume }, _series, _workFile).Should().Be("Series Title - v01");
        }

        [Test]
        public void should_join_full_edition_without_duplicates_or_missing_parts()
        {
            _german.EditionName = null;
            var volume = GivenWork(WorkKind.Volume, 1, _german);
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - v{volume:00} ({Edition Full})";

            Subject.BuildFileName(new List<Work> { volume }, _series, _workFile).Should().Be("Series Title - v01 (Hardcover - German)");
        }

        [Test]
        public void should_drop_repeated_full_edition_parts()
        {
            _german.EditionName = "Hardcover";
            var volume = GivenWork(WorkKind.Volume, 1, _german);
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - v{volume:00} ({Edition Full})";

            Subject.BuildFileName(new List<Work> { volume }, _series, _workFile).Should().Be("Series Title - v01 (Hardcover - German)");
        }

        [Test]
        public void should_leave_an_unknown_medium_out_of_full_edition()
        {
            _german.Medium = WorkCollectionMedium.Unknown;
            var volume = GivenWork(WorkKind.Volume, 1, _german);
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - v{volume:00} ({Edition Full})";

            Subject.BuildFileName(new List<Work> { volume }, _series, _workFile).Should().Be("Series Title - v01 (Deluxe Edition - German)");
        }

        [TestCase(WorkKind.Chapter, "", "Chapters")]
        [TestCase(WorkKind.Chapter, "issue", "Issues")]
        [TestCase(WorkKind.Volume, "", "Volumes")]
        [TestCase(WorkKind.Magazine, "", "Magazines")]
        public void should_name_full_edition_by_kind_without_name_and_language(WorkKind kind, string chapterTerm, string expected)
        {
            var edition = GivenEdition(null, null, WorkCollectionMedium.Unknown);
            edition.Kind = kind;
            _series.ChapterTerm = chapterTerm;
            var volume = GivenWork(WorkKind.Volume, 1, edition);
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - v{volume:00} ({Edition Full})";

            Subject.BuildFileName(new List<Work> { volume }, _series, _workFile).Should().Be($"Series Title - v01 ({expected})");
        }

        [TestCase(WorkKind.Chapter, false, true, "chapter", null, WorkCountType.Main, "Chapters")]
        [TestCase(WorkKind.Chapter, true, true, "chapter", null, WorkCountType.Main, "Chapters")]
        [TestCase(WorkKind.Volume, false, true, "chapter", null, WorkCountType.Main, "Chapters")]
        [TestCase(WorkKind.Volume, true, true, "chapter", null, WorkCountType.Main, "Chapters")]
        [TestCase(WorkKind.Volume, true, false, "chapter", null, WorkCountType.Main, "Chapters")]
        [TestCase(WorkKind.Chapter, false, true, "issue", null, WorkCountType.Main, "Issues")]
        [TestCase(WorkKind.Volume, true, true, "issue", null, WorkCountType.Main, "Issues")]
        [TestCase(WorkKind.Chapter, false, true, "chapter", 35, WorkCountType.Main, "Volume 35")]
        [TestCase(WorkKind.Volume, true, true, "chapter", 35, WorkCountType.Main, @"Chapters\Volume 35")]
        [TestCase(WorkKind.Chapter, false, true, "chapter", 0, WorkCountType.Main, "Specials")]
        [TestCase(WorkKind.Chapter, false, true, "chapter", null, WorkCountType.Extra, "Specials")]
        [TestCase(WorkKind.Volume, false, false, "chapter", null, WorkCountType.Main, "")]
        public void should_use_the_expected_folder_for_a_chapter(WorkKind selectedKind, bool editionFolder, bool volumeFolder, string chapterTerm, int? volumeNumber, WorkCountType countType, string folder)
        {
            var edition = GivenEdition(null, null, WorkCollectionMedium.Unknown);
            edition.Kind = WorkKind.Chapter;
            _series.SelectedCollectionId = selectedKind == WorkKind.Chapter ? edition.Id : _japanese.Id;
            _series.ChapterTerm = chapterTerm;
            _series.EditionFolder = editionFolder;
            _series.VolumeFolder = volumeFolder;
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - Ch{chapter:00}";
            var chapter = GivenWork(WorkKind.Chapter, 2, edition);
            chapter.CountType = countType;

            if (volumeNumber.HasValue)
            {
                GivenWork(WorkKind.Volume, volumeNumber.Value, _japanese, chapter);
            }

            _seriesWorks.ApplyLayout(_series.SelectedCollectionId);

            var works = new List<Work> { chapter };
            var expected = Path.Combine(_series.Path, folder.AsOsAgnostic());

            Subject.BuildFilePath(works, _series, _workFile, ".cbz").Should().Be(Path.Combine(expected, "Series Title - Ch02.cbz"));
            Subject.BuildVolumePath(_series, chapter.VolumeNumber ?? 0, works).Should().Be(expected);
        }

        [TestCase("chapter", false, "Chapters")]
        [TestCase("issue", false, "Issues")]
        [TestCase("chapter", true, "Series Title - Chapters")]
        public void should_use_the_series_chapter_folder_for_a_chapter_without_membership(string chapterTerm, bool hasChapterEdition, string folder)
        {
            _series.ChapterTerm = chapterTerm;
            _series.EditionFolder = true;
            _namingConfig.EditionFolderFormat = "{Series Title} - {Edition Full}";

            if (hasChapterEdition)
            {
                GivenEdition(null, null, WorkCollectionMedium.Unknown).Kind = WorkKind.Chapter;
            }

            var chapter = GivenWork(WorkKind.Chapter, 2, null);
            _seriesWorks.ApplyLayout(_series.SelectedCollectionId);

            Subject.BuildVolumePath(_series, 0, new List<Work> { chapter }).Should().Be(Path.Combine(_series.Path, folder));
        }

        [Test]
        public void should_use_the_chapter_folder_for_a_partial_of_an_uncollected_chapter()
        {
            var edition = GivenEdition(null, null, WorkCollectionMedium.Unknown);
            edition.Kind = WorkKind.Chapter;
            _series.SelectedCollectionId = _japanese.Id;
            var partial = GivenWork(WorkKind.PartialChapter, 1, edition);
            GivenWork(WorkKind.Chapter, 2, edition, partial);
            _seriesWorks.ApplyLayout(_series.SelectedCollectionId);

            partial.VolumeNumber.Should().BeNull();
            Subject.BuildVolumePath(_series, 0, new List<Work> { partial }).Should().Be(Path.Combine(_series.Path, "Chapters"));
        }

        [Test]
        public void should_put_the_edition_folder_between_the_series_and_volume_folder()
        {
            _series.EditionFolder = true;
            var volume = GivenWork(WorkKind.Volume, 1, _german);

            Path.GetDirectoryName(Subject.BuildFilePath(new List<Work> { volume }, _series, _workFile, ".cbz"))
                .Should().Be(Path.Combine(_series.Path, "Deluxe Edition - Hardcover - German", "Volume 01 (German)"));
        }

        [Test]
        public void should_put_the_file_in_the_edition_folder_without_volume_folders()
        {
            _series.EditionFolder = true;
            _series.VolumeFolder = false;
            var volume = GivenWork(WorkKind.Volume, 1, _german);

            Path.GetDirectoryName(Subject.BuildFilePath(new List<Work> { volume }, _series, _workFile, ".cbz"))
                .Should().Be(Path.Combine(_series.Path, "Deluxe Edition - Hardcover - German"));
        }

        [Test]
        public void should_name_the_edition_folder_by_the_full_edition_when_its_format_is_empty()
        {
            _series.EditionFolder = true;
            _namingConfig.EditionFolderFormat = "{Edition Name}";
            _german.EditionName = null;
            var volume = GivenWork(WorkKind.Volume, 1, _german);

            Path.GetDirectoryName(Subject.BuildFilePath(new List<Work> { volume }, _series, _workFile, ".cbz"))
                .Should().Be(Path.Combine(_series.Path, "Hardcover - German", "Volume 01 (German)"));
        }

        [Test]
        public void should_take_the_volume_title_from_the_file_edition_inside_an_edition_folder()
        {
            _series.EditionFolder = true;
            _namingConfig.EditionFolderFormat = "{Edition Language}";
            _namingConfig.VolumeFolderFormat = "Volume {volume:00} {Volume Title}";
            var japanese = GivenWork(WorkKind.Volume, 1, _japanese);
            japanese.Title = "Japanese Volume Title";
            japanese.InEdition = true;
            var german = GivenWork(WorkKind.Volume, 1, _german);
            german.Title = "German Volume Title";

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksBySeries(_series.Id))
                  .Returns(new List<Work> { japanese, german });

            Path.GetDirectoryName(Subject.BuildFilePath(new List<Work> { german }, _series, _workFile, ".cbz"))
                .Should().Be(Path.Combine(_series.Path, "German", "Volume 01 German Volume Title"));
        }

        [Test]
        public void should_build_the_edition_folder_from_its_format()
        {
            _namingConfig.EditionFolderFormat = "{Series Title} ({Edition Language})";

            Subject.GetEditionFolder(_series, _german).Should().Be("Series Title (German)");
        }
    }
}
