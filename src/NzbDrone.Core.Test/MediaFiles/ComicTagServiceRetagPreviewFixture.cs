using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Extras.Metadata.Consumers.ComicTags;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicTagServiceRetagPreviewFixture : ComicTagFixtureBase<ComicTagService>
    {
        private List<WorkFile> _files;

        [SetUp]
        public void SetupFiles()
        {
            var series = new Series { Id = 1, Title = "Test Manga", Path = @"C:\library\Test Manga".AsOsAgnostic() };
            var otherSeries = new Series { Id = 2, Title = "Test Magazine", Path = @"C:\library\Test Magazine".AsOsAgnostic() };

            _files = Enumerable.Range(1, 4).Select(i => new WorkFile
            {
                Id = i,
                SeriesId = i == 4 ? 2 : 1,
                Series = i == 4 ? otherSeries : series,
                RelativePath = $"Chapter {i}.cbz",
                Works = new List<Work> { new Work { Id = i == 4 ? 1 : i, Number = i == 4 ? 1 : i } },
                Languages = new List<Language> { Language.English },
                MediaInfo = new ComicMediaInfoModel { LanguageISO = "en" }
            }).ToList();

            GivenComicTags(ComicTagsWriteMode.AllFiles, ComicTagTestFormat.ComicInfo);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(It.IsAny<string>())).Returns(true);
            Mocker.GetMock<IComicArchiveWriter>().Setup(s => s.CanWrite(It.IsAny<string>())).Returns(true);

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesBySeries(1))
                  .Returns(_files.Where(f => f.SeriesId == 1).ToList());

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesByWorks(It.IsAny<List<int>>()))
                  .Returns<List<int>>(ids => _files.Where(f => ids.Contains(f.Works.Value[0].Id)).ToList());

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.Get(It.IsAny<int>()))
                  .Returns<int>(id => _files.Single(f => f.Id == id));
        }

        [Test]
        public void should_not_preview_when_comic_tags_is_disabled()
        {
            GivenComicTags(null);

            Subject.GetRetagPreviewsBySeries(1).Should().BeEmpty();
        }

        [Test]
        public void should_not_preview_files_without_existing_formats_when_only_updating_existing()
        {
            GivenComicTags(ComicTagsWriteMode.AllFiles, ComicTagTestFormat.ExistingOnly);

            Subject.GetRetagPreviewsBySeries(1).Should().BeEmpty();
        }

        [Test]
        public void should_preview_against_metron_info_when_file_has_no_comic_info()
        {
            GivenComicTags(ComicTagsWriteMode.AllFiles, ComicTagTestFormat.MetronInfo);
            Mocker.SetConstant<IMetronInfoMapper>(new MetronInfoMapper());
            GivenComicTagServices();
            Mocker.GetMock<IComicArchiveMetadataReader>()
                  .Setup(s => s.ExtractMetronInfo(It.IsAny<string>()))
                  .Returns(new MetronInfoModel { Series = new MetronInfoSeries { Name = "Old Title" }, Number = "1" });

            var preview = Subject.GetRetagPreview(1, 1).Single();

            preview.Changes["Series"].Item1.Should().Be("Old Title");
        }

        private List<int> PreviewedFileIds(List<RetagWorkFilePreview> previews)
        {
            return previews.Select(p => p.WorkFileId).ToList();
        }

        [Test]
        public void should_preview_every_file_of_series()
        {
            PreviewedFileIds(Subject.GetRetagPreviewsBySeries(1)).Should().BeEquivalentTo(new[] { 1, 2, 3 });
        }

        [Test]
        public void should_preview_only_files_of_volume_in_own_series()
        {
            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetVolumeWorks(1, 10))
                  .Returns(new List<Work> { new Work { Id = 1 }, new Work { Id = 2 } });

            PreviewedFileIds(Subject.GetRetagPreviews(1, 10)).Should().BeEquivalentTo(new[] { 1, 2 });
        }

        [Test]
        public void should_preview_only_files_of_year_in_own_series()
        {
            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetYearWorks(1, 2024))
                  .Returns(new List<Work> { new Work { Id = 3 } });

            PreviewedFileIds(Subject.GetYearRetagPreviews(1, 2024)).Should().BeEquivalentTo(new[] { 3 });
        }

        [Test]
        public void should_preview_single_file()
        {
            PreviewedFileIds(Subject.GetRetagPreview(1, 2)).Should().BeEquivalentTo(new[] { 2 });
        }

        [Test]
        public void should_not_preview_file_of_other_series()
        {
            Subject.GetRetagPreview(1, 4).Should().BeEmpty();
        }

        [Test]
        public void should_preview_metron_info_only_changes()
        {
            GivenComicTags(ComicTagsWriteMode.AllFiles, ComicTagTestFormat.MetronInfo);
            Mocker.SetConstant<IMetronInfoMapper>(new MetronInfoMapper());
            GivenComicTagServices();
            _files[0].Works.Value[0].Title = "Chapter Title";
            _files[0].LanguageDetected = true;
            _files[0].Works.Value[0].Titles = new List<WorkTitle> { new() { Language = Language.English, Title = "Chapter Title" } };

            var existing = Mocker.Resolve<IComicTagMapper>().ToMetronInfo(Mocker.Resolve<IComicTagBuilder>().BuildTag(_files[0], new ComicTagSeries(_files[0].Series, _files[0].Series, new List<string>())), _files[0].Series);
            existing.Stories.Clear();
            Mocker.GetMock<IComicArchiveMetadataReader>().Setup(s => s.ExtractMetronInfo(It.IsAny<string>())).Returns(existing);

            Subject.GetRetagPreview(1, 1).Single().Changes.Keys.Should().Contain("Stories").And.NotContain("Series");
        }

        [Test]
        public void should_not_preview_metron_info_fields_when_only_writing_comic_info()
        {
            _files[0].Works.Value[0].Title = "Chapter Title";
            Mocker.GetMock<IComicArchiveMetadataReader>().Setup(s => s.ExtractComicInfo(It.IsAny<string>())).Returns(() => BuildComicInfo(_files[0]));

            Subject.GetRetagPreview(1, 1).Should().BeEmpty();
        }

        [Test]
        public void should_not_preview_placeholder_title_when_only_writing_metron_info()
        {
            GivenComicTags(ComicTagsWriteMode.AllFiles, ComicTagTestFormat.MetronInfo);
            Mocker.SetConstant<IMetronInfoMapper>(new MetronInfoMapper());
            GivenComicTagServices();
            _files[0].Works.Value[0].Title = null;

            var existing = Mocker.Resolve<IComicTagMapper>().ToMetronInfo(Mocker.Resolve<IComicTagBuilder>().BuildTag(_files[0], new ComicTagSeries(_files[0].Series, _files[0].Series, new List<string>())), _files[0].Series);
            Mocker.GetMock<IComicArchiveMetadataReader>().Setup(s => s.ExtractMetronInfo(It.IsAny<string>())).Returns(existing);

            Subject.GetRetagPreview(1, 1).Should().BeEmpty();
        }
    }
}
