using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles.ChapterImport.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Specifications
{
    [TestFixture]
    public class FullVolumeSpecificationFixture : CoreTest<FullVolumeSpecification>
    {
        private LocalWork _localWork;

        [SetUp]
        public void Setup()
        {
            _localWork = new LocalWork
            {
                Path = @"C:\Test\30 Series Title\30.series.title.v01c01.pdf".AsOsAgnostic(),
                Size = 100,
                Series = Builder<Series>.CreateNew().Build(),
                FileChapterInfo = new ParsedWorkInfo
                {
                    FullVolume = false
                },
                Works = new List<Work>()
            };
        }

        [Test]
        public void should_return_true_if_no_fileinfo_available()
        {
            _localWork.FileChapterInfo = null;
            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_when_file_contains_the_full_volume()
        {
            _localWork.FileChapterInfo.FullVolume = true;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeFalse();
        }

        [TestCase(WorkKind.Chapter)]
        [TestCase(WorkKind.Volume)]
        public void should_return_true_when_title_only_file_matched_the_one_shot_work(WorkKind kind)
        {
            _localWork.FileChapterInfo.FullVolume = true;
            _localWork.FileChapterInfo.IsVolumeTitle = true;
            _localWork.Works = new List<Work> { new Work { Kind = kind } };

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_when_file_does_not_contain_the_full_volume()
        {
            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_when_volume_pack_file_matched_volume_and_pack_chapters()
        {
            _localWork.FileChapterInfo.FullVolume = true;
            _localWork.FileChapterInfo.PackChapterNumbers = [10, 11];
            _localWork.Works = new List<Work>
            {
                new Work { Kind = WorkKind.Volume, Number = 1 },
                new Work { Kind = WorkKind.Chapter, Number = 10 },
                new Work { Kind = WorkKind.Chapter, Number = 11 }
            };

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_when_full_volume_file_matched_chapters_without_pack_chapters()
        {
            _localWork.FileChapterInfo.FullVolume = true;
            _localWork.Works = new List<Work>
            {
                new Work { Kind = WorkKind.Volume, Number = 1 },
                new Work { Kind = WorkKind.Chapter, Number = 10 }
            };

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_when_full_volume_file_matched_volume_work()
        {
            _localWork.FileChapterInfo.FullVolume = true;
            _localWork.Works = new List<Work> { new Work { Kind = WorkKind.Volume, Number = 1 } };

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_when_full_volume_file_matched_chapter_works()
        {
            _localWork.FileChapterInfo.FullVolume = true;
            _localWork.Works = new List<Work> { new Work { Kind = WorkKind.Chapter, Number = 1 } };

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_for_chapter_file_inside_full_volume_download()
        {
            _localWork.DownloadClientChapterInfo = new ParsedWorkInfo { FullVolume = true };
            _localWork.FolderChapterInfo = new ParsedWorkInfo { FullVolume = true };
            _localWork.Works = new List<Work> { new Work { Kind = WorkKind.Chapter, Number = 1 } };

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_when_single_file_spans_multiple_volumes()
        {
            _localWork.FileChapterInfo.FullVolume = true;
            _localWork.Works = new List<Work>
            {
                new Work { Kind = WorkKind.Volume, Number = 1 },
                new Work { Kind = WorkKind.Volume, Number = 2 }
            };

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }
    }
}
