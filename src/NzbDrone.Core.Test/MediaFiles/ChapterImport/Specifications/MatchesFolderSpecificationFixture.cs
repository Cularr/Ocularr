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
        private LocalWork _localWork;

        [SetUp]
        public void Setup()
        {
            _localWork = Builder<LocalWork>.CreateNew()
                                                 .With(l => l.Path = @"C:\Test\Unsorted\Series.Title.V01C01.720p.Digital\Chapter 05.cbz".AsOsAgnostic())
                                                 .With(l => l.FileChapterInfo =
                                                     Builder<ParsedWorkInfo>.CreateNew()
                                                                               .With(p => p.ChapterNumbers = new decimal[] { 5 })
                                                                               .With(p => p.VolumeNumber = 1)
                                                                               .With(p => p.FullVolume = false)
                                                                               .Build())
                                                 .With(l => l.FolderChapterInfo =
                                                     Builder<ParsedWorkInfo>.CreateNew()
                                                                               .With(p => p.ChapterNumbers = new decimal[] { 1 })
                                                                               .With(p => p.VolumeNumber = 1)
                                                                               .With(p => p.FullVolume = false)
                                                                               .Build())
                                                 .Build();
        }

        private void GivenChapters(ParsedWorkInfo parsedWorkInfo, decimal[] chapterNumbers)
        {
            var volumeNumber = parsedWorkInfo.VolumeNumber.Value;

            var chapters = chapterNumbers.Select(n => (int)n).Select(n =>
                Builder<Chapter>.CreateNew()
                                .With(e => e.Id = (volumeNumber * 10) + n)
                                .With(e => e.VolumeNumber = volumeNumber)
                                .With(e => e.ChapterNumber = n)
                                .Build())
            .ToList();

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetChapters(parsedWorkInfo, It.IsAny<Series>(), true, null))
                  .Returns(chapters);
        }

        [Test]
        public void should_be_accepted_for_existing_file()
        {
            _localWork.ExistingFile = true;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_folder_name_is_not_parseable()
        {
            _localWork.Path = @"C:\Test\Unsorted\Series.Title\Chapter 01.cbz".AsOsAgnostic();
            _localWork.FolderChapterInfo = null;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_file_name_is_not_parseable()
        {
            _localWork.Path = @"C:\Test\Unsorted\Series.Title.V01C01\AFDAFD.cbz".AsOsAgnostic();
            _localWork.FileChapterInfo = null;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_should_be_accepted_for_full_volume()
        {
            _localWork.Path = @"C:\Test\Unsorted\Series.Title.V01\Chapter 01.cbz".AsOsAgnostic();
            _localWork.FolderChapterInfo.ChapterNumbers = Array.Empty<decimal>();
            _localWork.FolderChapterInfo.FullVolume = true;

            GivenChapters(_localWork.FileChapterInfo, _localWork.FileChapterInfo.ChapterNumbers);
            GivenChapters(_localWork.FolderChapterInfo, new decimal[] { 1, 2, 3, 4, 5 });

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_file_and_folder_have_the_same_chapter()
        {
            _localWork.FileChapterInfo.ChapterNumbers = new decimal[] { 1 };
            _localWork.FolderChapterInfo.ChapterNumbers = new decimal[] { 1 };
            _localWork.Path = @"C:\Test\Unsorted\Series.Title.V01C01.720p.Digital\Chapter 01.cbz".AsOsAgnostic();

            GivenChapters(_localWork.FileChapterInfo, _localWork.FileChapterInfo.ChapterNumbers);
            GivenChapters(_localWork.FolderChapterInfo, _localWork.FolderChapterInfo.ChapterNumbers);

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_file_is_one_chapter_in_folder()
        {
            _localWork.FileChapterInfo.ChapterNumbers = new decimal[] { 1 };
            _localWork.FolderChapterInfo.ChapterNumbers = new decimal[] { 1 };
            _localWork.Path = @"C:\Test\Unsorted\Series.Title.V01C01-C02.720p.Digital\Chapter 01.cbz".AsOsAgnostic();

            GivenChapters(_localWork.FileChapterInfo, _localWork.FileChapterInfo.ChapterNumbers);
            GivenChapters(_localWork.FolderChapterInfo, _localWork.FolderChapterInfo.ChapterNumbers);

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_disregard_subfolder()
        {
            _localWork.FileChapterInfo.ChapterNumbers = new decimal[] { 5, 6 };
            _localWork.FolderChapterInfo.ChapterNumbers = new decimal[] { 1, 2 };
            _localWork.Path = @"C:\Test\Unsorted\Series.Title.V01C01-C02.720p.Digital\Chapter 05-06.cbz".AsOsAgnostic();

            GivenChapters(_localWork.FileChapterInfo, _localWork.FileChapterInfo.ChapterNumbers);
            GivenChapters(_localWork.FolderChapterInfo, _localWork.FolderChapterInfo.ChapterNumbers);

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_rejected_if_file_and_folder_do_not_have_same_chapter()
        {
            _localWork.Path = @"C:\Test\Unsorted\Series.Title.V01C01.720p.Digital\Chapter 05.cbz".AsOsAgnostic();

            GivenChapters(_localWork.FileChapterInfo, _localWork.FileChapterInfo.ChapterNumbers);
            GivenChapters(_localWork.FolderChapterInfo, _localWork.FolderChapterInfo.ChapterNumbers);

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_rejected_if_file_and_folder_do_not_have_the_same_chapters()
        {
            _localWork.FileChapterInfo.ChapterNumbers = new decimal[] { 5, 6 };
            _localWork.FolderChapterInfo.ChapterNumbers = new decimal[] { 1, 2 };
            _localWork.Path = @"C:\Test\Unsorted\Series.Title.V01C01-C02.720p.Digital\Chapter 05-06.cbz".AsOsAgnostic();

            GivenChapters(_localWork.FileChapterInfo, _localWork.FileChapterInfo.ChapterNumbers);
            GivenChapters(_localWork.FolderChapterInfo, _localWork.FolderChapterInfo.ChapterNumbers);

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_rejected_if_file_and_folder_do_not_have_chapters_from_the_same_volume()
        {
            _localWork.FileChapterInfo.VolumeNumber = 2;
            _localWork.FileChapterInfo.ChapterNumbers = new decimal[] { 1 };

            _localWork.FolderChapterInfo.FullVolume = true;
            _localWork.FolderChapterInfo.VolumeNumber = 1;
            _localWork.FolderChapterInfo.ChapterNumbers = new decimal[] { 1, 2 };

            GivenChapters(_localWork.FileChapterInfo, _localWork.FileChapterInfo.ChapterNumbers);
            GivenChapters(_localWork.FolderChapterInfo, _localWork.FolderChapterInfo.ChapterNumbers);

            _localWork.Path = @"C:\Test\Unsorted\Series.Title.V01.720p.Digital\V02C01.cbz".AsOsAgnostic();

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_rejected_if_file_and_folder_do_not_have_chapters_from_the_same_partial_volume()
        {
            _localWork.FileChapterInfo.VolumeNumber = 2;
            _localWork.FileChapterInfo.ChapterNumbers = new decimal[] { 1 };

            _localWork.FolderChapterInfo.VolumeNumber = 1;
            _localWork.FolderChapterInfo.ChapterNumbers = new decimal[] { 1, 2 };

            GivenChapters(_localWork.FileChapterInfo, _localWork.FileChapterInfo.ChapterNumbers);
            GivenChapters(_localWork.FolderChapterInfo, _localWork.FolderChapterInfo.ChapterNumbers);

            _localWork.Path = @"C:\Test\Unsorted\Series.Title.V01.720p.Digital\V02C01.cbz".AsOsAgnostic();

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_accepted_if_file_and_folder_have_chapters_from_the_same_volume()
        {
            _localWork.FileChapterInfo.VolumeNumber = 1;
            _localWork.FileChapterInfo.ChapterNumbers = new decimal[] { 1 };

            _localWork.FolderChapterInfo.FullVolume = true;
            _localWork.FolderChapterInfo.VolumeNumber = 1;
            _localWork.FolderChapterInfo.ChapterNumbers = new decimal[] { 1, 2 };

            GivenChapters(_localWork.FileChapterInfo, _localWork.FileChapterInfo.ChapterNumbers);
            GivenChapters(_localWork.FolderChapterInfo, _localWork.FolderChapterInfo.ChapterNumbers);

            _localWork.Path = @"C:\Test\Unsorted\Series.Title.V01.720p.Digital\V01C01.cbz".AsOsAgnostic();

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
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

            var localWork = new LocalWork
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

            Subject.IsSatisfiedBy(localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_file_has_absolute_chapter_number_and_folder_uses_standard()
        {
            _localWork.FileChapterInfo.VolumeNumber = 1;
            _localWork.FileChapterInfo.AbsoluteChapterNumbers = new decimal[] { 1 };

            _localWork.FolderChapterInfo.VolumeNumber = 1;
            _localWork.FolderChapterInfo.ChapterNumbers = new decimal[] { 1, 2 };

            GivenChapters(_localWork.FileChapterInfo, new decimal[] { 1 });
            GivenChapters(_localWork.FolderChapterInfo, _localWork.FolderChapterInfo.ChapterNumbers);

            _localWork.Path = @"C:\Test\Unsorted\Series.Title.V01.720p.Digital\Chapter 001.cbz".AsOsAgnostic();

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_scene_volume_number_matches_but_volume_number_does_not()
        {
            _localWork.Path = @"C:\Test\Unsorted\Series.Title.V01\Chapter 01.cbz".AsOsAgnostic();
            _localWork.FolderChapterInfo.ChapterNumbers = Array.Empty<decimal>();
            _localWork.FolderChapterInfo.FullVolume = true;

            var chapter = Builder<Chapter>.CreateNew()
                .With(e => e.Id = (1 * 10) + 5)
                .With(e => e.VolumeNumber = 5)
                .With(e => e.SceneVolumeNumber = 1)
                .With(e => e.ChapterNumber = 5)
                .Build();

            Mocker.GetMock<IParsingService>()
                .Setup(s => s.GetChapters(_localWork.FileChapterInfo, It.IsAny<Series>(), true, null))
                .Returns(new List<Chapter> { chapter });

            GivenChapters(_localWork.FolderChapterInfo, new decimal[] { 1, 2, 3, 4, 5 });

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }
    }
}
