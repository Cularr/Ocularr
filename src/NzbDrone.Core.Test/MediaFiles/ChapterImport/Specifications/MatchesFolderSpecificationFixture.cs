using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles.ChapterImport.Specifications;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Specifications
{
    [TestFixture]
    public class MatchesFolderSpecificationFixture : CoreTest<MatchesFolderSpecification>
    {
        private LocalChapter _localChapter;

        [SetUp]
        public void Setup()
        {
            _localChapter = Builder<LocalChapter>.CreateNew()
                                                 .With(l => l.Path = @"C:\Test\Unsorted\Series.Title.V01C01.720p.Digital\Chapter 05.cbz".AsOsAgnostic())
                                                 .With(l => l.FileChapterInfo =
                                                     Builder<ParsedChapterInfo>.CreateNew()
                                                                               .With(p => p.ChapterNumbers = new[] { 5 })
                                                                               .With(p => p.VolumeNumber = 1)
                                                                               .With(p => p.FullVolume = false)
                                                                               .Build())
                                                 .With(l => l.FolderChapterInfo =
                                                     Builder<ParsedChapterInfo>.CreateNew()
                                                                               .With(p => p.ChapterNumbers = new[] { 1 })
                                                                               .With(p => p.VolumeNumber = 1)
                                                                               .With(p => p.FullVolume = false)
                                                                               .Build())
                                                 .Build();
        }

        private void GivenChapters(ParsedChapterInfo parsedChapterInfo, int[] chapterNumbers)
        {
            var volumeNumber = parsedChapterInfo.VolumeNumber.Value;

            var chapters = chapterNumbers.Select(n =>
                Builder<Chapter>.CreateNew()
                                .With(e => e.Id = (volumeNumber * 10) + n)
                                .With(e => e.VolumeNumber = volumeNumber)
                                .With(e => e.ChapterNumber = n)
                                .Build())
            .ToList();

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetChapters(parsedChapterInfo, It.IsAny<Series>(), true, null))
                  .Returns(chapters);
        }

        [Test]
        public void should_be_accepted_for_existing_file()
        {
            _localChapter.ExistingFile = true;

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_folder_name_is_not_parseable()
        {
            _localChapter.Path = @"C:\Test\Unsorted\Series.Title\Chapter 01.cbz".AsOsAgnostic();
            _localChapter.FolderChapterInfo = null;

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_file_name_is_not_parseable()
        {
            _localChapter.Path = @"C:\Test\Unsorted\Series.Title.V01C01\AFDAFD.cbz".AsOsAgnostic();
            _localChapter.FileChapterInfo = null;

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_should_be_accepted_for_full_volume()
        {
            _localChapter.Path = @"C:\Test\Unsorted\Series.Title.V01\Chapter 01.cbz".AsOsAgnostic();
            _localChapter.FolderChapterInfo.ChapterNumbers = Array.Empty<int>();
            _localChapter.FolderChapterInfo.FullVolume = true;

            GivenChapters(_localChapter.FileChapterInfo, _localChapter.FileChapterInfo.ChapterNumbers);
            GivenChapters(_localChapter.FolderChapterInfo, new[] { 1, 2, 3, 4, 5 });

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_file_and_folder_have_the_same_chapter()
        {
            _localChapter.FileChapterInfo.ChapterNumbers = new[] { 1 };
            _localChapter.FolderChapterInfo.ChapterNumbers = new[] { 1 };
            _localChapter.Path = @"C:\Test\Unsorted\Series.Title.V01C01.720p.Digital\Chapter 01.cbz".AsOsAgnostic();

            GivenChapters(_localChapter.FileChapterInfo, _localChapter.FileChapterInfo.ChapterNumbers);
            GivenChapters(_localChapter.FolderChapterInfo, _localChapter.FolderChapterInfo.ChapterNumbers);

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_file_is_one_chapter_in_folder()
        {
            _localChapter.FileChapterInfo.ChapterNumbers = new[] { 1 };
            _localChapter.FolderChapterInfo.ChapterNumbers = new[] { 1 };
            _localChapter.Path = @"C:\Test\Unsorted\Series.Title.V01C01-C02.720p.Digital\Chapter 01.cbz".AsOsAgnostic();

            GivenChapters(_localChapter.FileChapterInfo, _localChapter.FileChapterInfo.ChapterNumbers);
            GivenChapters(_localChapter.FolderChapterInfo, _localChapter.FolderChapterInfo.ChapterNumbers);

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_disregard_subfolder()
        {
            _localChapter.FileChapterInfo.ChapterNumbers = new[] { 5, 6 };
            _localChapter.FolderChapterInfo.ChapterNumbers = new[] { 1, 2 };
            _localChapter.Path = @"C:\Test\Unsorted\Series.Title.V01C01-C02.720p.Digital\Chapter 05-06.cbz".AsOsAgnostic();

            GivenChapters(_localChapter.FileChapterInfo, _localChapter.FileChapterInfo.ChapterNumbers);
            GivenChapters(_localChapter.FolderChapterInfo, _localChapter.FolderChapterInfo.ChapterNumbers);

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_rejected_if_file_and_folder_do_not_have_same_chapter()
        {
            _localChapter.Path = @"C:\Test\Unsorted\Series.Title.V01C01.720p.Digital\Chapter 05.cbz".AsOsAgnostic();

            GivenChapters(_localChapter.FileChapterInfo, _localChapter.FileChapterInfo.ChapterNumbers);
            GivenChapters(_localChapter.FolderChapterInfo, _localChapter.FolderChapterInfo.ChapterNumbers);

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_rejected_if_file_and_folder_do_not_have_the_same_chapters()
        {
            _localChapter.FileChapterInfo.ChapterNumbers = new[] { 5, 6 };
            _localChapter.FolderChapterInfo.ChapterNumbers = new[] { 1, 2 };
            _localChapter.Path = @"C:\Test\Unsorted\Series.Title.V01C01-C02.720p.Digital\Chapter 05-06.cbz".AsOsAgnostic();

            GivenChapters(_localChapter.FileChapterInfo, _localChapter.FileChapterInfo.ChapterNumbers);
            GivenChapters(_localChapter.FolderChapterInfo, _localChapter.FolderChapterInfo.ChapterNumbers);

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_rejected_if_file_and_folder_do_not_have_chapters_from_the_same_volume()
        {
            _localChapter.FileChapterInfo.VolumeNumber = 2;
            _localChapter.FileChapterInfo.ChapterNumbers = new[] { 1 };

            _localChapter.FolderChapterInfo.FullVolume = true;
            _localChapter.FolderChapterInfo.VolumeNumber = 1;
            _localChapter.FolderChapterInfo.ChapterNumbers = new[] { 1, 2 };

            GivenChapters(_localChapter.FileChapterInfo, _localChapter.FileChapterInfo.ChapterNumbers);
            GivenChapters(_localChapter.FolderChapterInfo, _localChapter.FolderChapterInfo.ChapterNumbers);

            _localChapter.Path = @"C:\Test\Unsorted\Series.Title.V01.720p.Digital\V02C01.cbz".AsOsAgnostic();

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_rejected_if_file_and_folder_do_not_have_chapters_from_the_same_partial_volume()
        {
            _localChapter.FileChapterInfo.VolumeNumber = 2;
            _localChapter.FileChapterInfo.ChapterNumbers = new[] { 1 };

            _localChapter.FolderChapterInfo.VolumeNumber = 1;
            _localChapter.FolderChapterInfo.ChapterNumbers = new[] { 1, 2 };

            GivenChapters(_localChapter.FileChapterInfo, _localChapter.FileChapterInfo.ChapterNumbers);
            GivenChapters(_localChapter.FolderChapterInfo, _localChapter.FolderChapterInfo.ChapterNumbers);

            _localChapter.Path = @"C:\Test\Unsorted\Series.Title.V01.720p.Digital\V02C01.cbz".AsOsAgnostic();

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_accepted_if_file_and_folder_have_chapters_from_the_same_volume()
        {
            _localChapter.FileChapterInfo.VolumeNumber = 1;
            _localChapter.FileChapterInfo.ChapterNumbers = new[] { 1 };

            _localChapter.FolderChapterInfo.FullVolume = true;
            _localChapter.FolderChapterInfo.VolumeNumber = 1;
            _localChapter.FolderChapterInfo.ChapterNumbers = new[] { 1, 2 };

            GivenChapters(_localChapter.FileChapterInfo, _localChapter.FileChapterInfo.ChapterNumbers);
            GivenChapters(_localChapter.FolderChapterInfo, _localChapter.FolderChapterInfo.ChapterNumbers);

            _localChapter.Path = @"C:\Test\Unsorted\Series.Title.V01.720p.Digital\V01C01.cbz".AsOsAgnostic();

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_both_file_and_folder_info_map_to_same_special()
        {
            var folderTitle = "Some.Special.v02.Special.ScanHD-TestGroup";
            var fileTitle = "Some.Special.v02.Special.ScanHD-TestGroup.cbz";

            var folderInfo = Parser.Parser.ParseTitle(folderTitle);
            var fileInfo = Parser.Parser.ParseTitle(fileTitle);

            folderInfo.Should().NotBeNull("folder title should be parseable");
            fileInfo.Should().NotBeNull("file title should be parseable");

            var localChapter = new LocalChapter
            {
                FileChapterInfo = fileInfo,
                FolderChapterInfo = folderInfo,
                Series = new Comic.Series
                {
                    Id = 1,
                    Title = "Some Special"
                }
            };

            var chapters = new List<Chapter>
            {
                Builder<Chapter>.CreateNew()
                    .With(e => e.Id = 1)
                    .With(e => e.VolumeNumber = 2)
                    .With(e => e.ChapterNumber = 1)
                    .Build()
            };

            Mocker.GetMock<IParsingService>()
                .Setup(s => s.GetChapters(fileInfo, It.IsAny<Series>(), true, null))
                .Returns(chapters);

            Mocker.GetMock<IParsingService>()
                .Setup(s => s.GetChapters(folderInfo, It.IsAny<Series>(), true, null))
                .Returns(chapters);

            Subject.IsSatisfiedBy(localChapter, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_file_has_absolute_chapter_number_and_folder_uses_standard()
        {
            _localChapter.FileChapterInfo.VolumeNumber = 1;
            _localChapter.FileChapterInfo.AbsoluteChapterNumbers = new[] { 1 };

            _localChapter.FolderChapterInfo.VolumeNumber = 1;
            _localChapter.FolderChapterInfo.ChapterNumbers = new[] { 1, 2 };

            GivenChapters(_localChapter.FileChapterInfo, new[] { 1 });
            GivenChapters(_localChapter.FolderChapterInfo, _localChapter.FolderChapterInfo.ChapterNumbers);

            _localChapter.Path = @"C:\Test\Unsorted\Series.Title.V01.720p.Digital\Chapter 001.cbz".AsOsAgnostic();

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_scene_volume_number_matches_but_volume_number_does_not()
        {
            _localChapter.Path = @"C:\Test\Unsorted\Series.Title.V01\Chapter 01.cbz".AsOsAgnostic();
            _localChapter.FolderChapterInfo.ChapterNumbers = Array.Empty<int>();
            _localChapter.FolderChapterInfo.FullVolume = true;

            var chapter = Builder<Chapter>.CreateNew()
                .With(e => e.Id = (1 * 10) + 5)
                .With(e => e.VolumeNumber = 5)
                .With(e => e.SceneVolumeNumber = 1)
                .With(e => e.ChapterNumber = 5)
                .Build();

            Mocker.GetMock<IParsingService>()
                .Setup(s => s.GetChapters(_localChapter.FileChapterInfo, It.IsAny<Series>(), true, null))
                .Returns(new List<Chapter> { chapter });

            GivenChapters(_localChapter.FolderChapterInfo, new[] { 1, 2, 3, 4, 5 });

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeTrue();
        }
    }
}
