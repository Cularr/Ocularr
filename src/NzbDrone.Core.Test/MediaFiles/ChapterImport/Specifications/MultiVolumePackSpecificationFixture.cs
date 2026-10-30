using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.ChapterImport.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Specifications
{
    [TestFixture]
    public class MultiVolumePackSpecificationFixture : CoreTest<MultiVolumePackSpecification>
    {
        private LocalWork _localWork;

        [SetUp]
        public void Setup()
        {
            _localWork = new LocalWork
            {
                Path = @"C:\Test\Series.Title.v01-v03\Series.Title.v02.c005.cbz".AsOsAgnostic(),
                Series = Builder<Series>.CreateNew().Build(),
                DownloadClientChapterInfo = Parser.Parser.ParseTitle("Series.Title.v01-v03.Digital-RlsGrp"),
                FileChapterInfo = Parser.Parser.ParseTitle("Series.Title.v02.c005.Digital-RlsGrp")
            };
        }

        private void GivenFileName(string fileName)
        {
            _localWork.FileChapterInfo = Parser.Parser.ParseTitle(fileName);
        }

        private void GivenChapterFileInFolder(string path, Work work)
        {
            _localWork.Path = path.AsOsAgnostic();
            _localWork.Works = new List<Work> { work };
            GivenFileName(Path.GetFileNameWithoutExtension(_localWork.Path));
        }

        private void GivenSeriesWorks(params Work[] works)
        {
            Mocker.GetMock<IWorkService>().Setup(s => s.GetSeriesWorks(It.IsAny<int>())).Returns(new SeriesWorks { Works = works.ToList() });
        }

        private static Work Chapter(int volume, decimal number)
        {
            return new Work { VolumeNumber = volume, Number = number, Kind = WorkKind.Chapter };
        }

        private void GivenPathInFolder(string path, Work work)
        {
            _localWork.Path = path.AsOsAgnostic();
            _localWork.Works = new List<Work> { work };
            _localWork.FileChapterInfo = Parser.Parser.ParsePath(_localWork.Path);
        }

        [Test]
        public void should_accept_if_download_is_not_multi_volume()
        {
            _localWork.DownloadClientChapterInfo = Parser.Parser.ParseTitle("Series.Title.v01.Digital-RlsGrp");
            _localWork.FileChapterInfo = null;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_if_file_has_volume_number()
        {
            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_existing_file()
        {
            _localWork.ExistingFile = true;
            _localWork.FileChapterInfo = null;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_if_file_could_not_be_parsed()
        {
            _localWork.FileChapterInfo = null;

            var result = Subject.IsSatisfiedBy(_localWork, null);

            result.Accepted.Should().BeFalse();
            result.Reason.Should().Be(ImportRejectionReason.MultiVolume);
        }

        [Test]
        public void should_reject_if_folder_is_multi_volume_and_file_could_not_be_parsed()
        {
            _localWork.DownloadClientChapterInfo = null;
            _localWork.FolderChapterInfo = Parser.Parser.ParseTitle("Series.Title.v01-v03.Digital-RlsGrp");
            GivenFileName("Series Title Extras (RlsGrp)");

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_accept_file_identified_by_chapter_number_alone()
        {
            _localWork.Works = new List<Work> { new Work { VolumeNumber = 1, Number = 1 } };
            _localWork.FileChapterInfo = new ParsedWorkInfo { VolumeNumbers = [], ChapterNumbers = [1], AbsoluteChapterNumbers = [] };

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [TestCase(1, 2)]
        [TestCase(2, 3)]
        public void should_reject_chapter_file_when_numbers_restart_in_pack_volumes(int firstVolume, int secondVolume)
        {
            GivenSeriesWorks(Chapter(firstVolume, 3), Chapter(secondVolume, 3));
            GivenPathInFolder(@"C:\Test\Series Title v01-v03 (Digital)\Series Title #003.cbz", Chapter(firstVolume, 3));

            var result = Subject.IsSatisfiedBy(_localWork, null);

            result.Accepted.Should().BeFalse();
            result.Reason.Should().Be(ImportRejectionReason.MultiVolume);
        }

        [TestCase(1)]
        [TestCase(1, 5)]
        public void should_accept_chapter_file_when_number_is_unique_in_pack_volumes(params int[] volumes)
        {
            GivenSeriesWorks(volumes.Select(v => Chapter(v, 3)).ToArray());
            GivenPathInFolder(@"C:\Test\Series Title v01-v03 (Digital)\Series Title #003.cbz", Chapter(1, 3));

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_chapter_range_across_pack_volumes_with_unique_numbers()
        {
            GivenSeriesWorks(Chapter(1, 8), Chapter(2, 9));
            GivenPathInFolder(@"C:\Test\Series Title v01-v03 (Digital)\Series Title c008-009.cbz", Chapter(1, 8));
            _localWork.Works.Add(Chapter(2, 9));

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_decimal_chapter_published_in_one_pack_volume()
        {
            GivenSeriesWorks(Chapter(1, 3), Chapter(2, 3), Chapter(2, 3.1m));
            GivenPathInFolder(@"C:\Test\Series Title v01-v03 (Digital)\Series Title c003.1.cbz", Chapter(2, 3.1m));

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_chapter_file_without_volume_number()
        {
            _localWork.FileChapterInfo = new ParsedWorkInfo { VolumeNumbers = [1], ChapterNumbers = [5], AbsoluteChapterNumbers = [], IsMiniSeries = true };

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [TestCase(@"C:\Test\Series Title v01-v03 (Digital)\c05.cbz")]
        [TestCase(@"C:\Test\Series Title v01-v03 (Digital)\001.cbz")]
        [TestCase(@"C:\Test\Series Title v01-v03 (Digital)\Bonus Stories.cbz")]
        [TestCase(@"C:\Test\Series Title v01-v03 (Digital)\Series Title v02 (Digital) (Group)\Bonus Stories.cbz")]
        [TestCase(@"C:\Test\Series Title v01-v03 (Digital)\Series Title v02 (Digital) (Group)\c09.cbz")]
        [TestCase(@"C:\Test\Series Title v01-v03 (Digital)\Series Title v02 (Digital)\Volume 3.cbz")]
        [TestCase(@"C:\Test\Series Title v01-v03 (Digital)\Volume 2\v02.cbz")]
        public void should_reject_file_that_only_takes_volumes_from_the_pack_folder(string path)
        {
            GivenPathInFolder(path, new Work { VolumeNumber = 1, Number = 1 });

            var result = Subject.IsSatisfiedBy(_localWork, null);

            result.Accepted.Should().BeFalse();
            result.Reason.Should().Be(ImportRejectionReason.MultiVolume);
        }

        [Test]
        public void should_reject_volume_file_mapped_to_the_whole_pack()
        {
            GivenPathInFolder(@"C:\Test\Series Title v01-v03 (Digital)\Volume 2.cbz", new Work { VolumeNumber = 2, Number = 2 });
            _localWork.Works.Add(new Work { VolumeNumber = 1, Number = 1 });
            _localWork.Works.Add(new Work { VolumeNumber = 3, Number = 3 });

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_not_read_a_volume_from_folders_outside_the_pack()
        {
            GivenPathInFolder(@"C:\volume1\downloads\Series Title v01-v03 (Digital).cbz", new Work { VolumeNumber = 2, Number = 2 });
            _localWork.Works.Add(new Work { VolumeNumber = 3, Number = 3 });

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_read_volume_folders_inside_an_extracted_archive()
        {
            GivenChapterFileInFolder(@"C:\Temp\ocularr_unpack\0123abcd\Volume 2\Series Title 005 (RlsGrp).cbz", new Work { VolumeNumber = 1, Number = 5 });

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_accept_volume_file_with_listed_loose_chapters()
        {
            GivenPathInFolder(@"C:\Test\Series Title v01-v03 (Digital)\Series Title v02 + 015-016 (Digital).cbz", new Work { VolumeNumber = 2, Number = 2 });
            _localWork.Works.Add(new Work { VolumeNumber = 3, Number = 15 });
            _localWork.Works.Add(new Work { VolumeNumber = 3, Number = 16 });

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [TestCase(@"C:\Test\Series Title v01-v03 (Digital)\Series Title v02 + 018-020 (Digital)\Series Title 018.cbz")]
        [TestCase(@"C:\Test\Series Title v01-v03 (Digital)\Volume 2 + 018-020\Series Title 018.cbz")]
        [TestCase(@"C:\Test\Series Title v01-v03 (Digital)\Series Title v02 + 18-20\Series Title 018.cbz")]
        [TestCase(@"C:\Test\Series Title v01-v03 (Digital)\Series Title v02 & Chapters 018-020\Series Title 018.cbz")]
        [TestCase(@"C:\Test\Series Title v01-v03 (Digital)\Series Title v02 + Chapters 018-020\Series Title 018.cbz")]
        [TestCase(@"C:\Test\Series Title v01-v03 (Digital)\Volume 2 (Digital) + 018-020\Series Title 018.cbz")]
        [TestCase(@"C:\Test\Series Title v01-v03 (Digital)\Volume 2 ＋ 018-020\Series Title 018.cbz")]
        [TestCase(@"C:\Test\Series Title v01-v03 (Digital)\Volume 2 & 018-020\Series Title 018.cbz")]
        public void should_not_treat_folder_with_loose_chapters_as_volume_folder(string path)
        {
            GivenPathInFolder(path, new Work { VolumeNumber = 3, Number = 18 });

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_issue_with_placeholder_volume()
        {
            _localWork.Works = new List<Work> { new Work { VolumeNumber = 3, Number = 78 } };
            _localWork.FileChapterInfo = new ParsedWorkInfo { VolumeNumbers = [0], ChapterNumbers = [], AbsoluteChapterNumbers = [], IssueLabel = "078.BEY" };

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_file_named_after_the_pack()
        {
            GivenPathInFolder(@"C:\Test\Series Title v01-v03 (Digital)\Series Title v01-v03 (Digital).cbz", new Work { VolumeNumber = 1, Number = 1 });

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [TestCase(@"C:\Test\Series Title v01-v03 (Digital)\Volume 2\Series Title c08.cbz", 2)]
        [TestCase(@"C:\Test\Series Title v01-v03 (Digital)\Volume 2\008.cbz", 2)]
        [TestCase(@"C:\Test\Series Title v01-v03 (Digital)\Series Title v02 c008.cbz", 2)]
        public void should_accept_chapter_file_mapped_to_its_volume_folder(string path, int volume)
        {
            GivenPathInFolder(path, new Work { VolumeNumber = volume, Number = 8 });

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [TestCase(@"C:\Test\Series Title v01-v03 (Digital)\Volume 2\Series Title c05.cbz")]
        public void should_reject_chapter_file_mapped_outside_its_volume_folder(string path)
        {
            GivenPathInFolder(path, new Work { VolumeNumber = 1, Number = 5 });

            var result = Subject.IsSatisfiedBy(_localWork, null);

            result.Accepted.Should().BeFalse();
            result.Reason.Should().Be(ImportRejectionReason.MultiVolume);
        }

        [Test]
        public void should_accept_chapter_numbered_file()
        {
            GivenFileName("Series Title 005 (RlsGrp)");

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [TestCase(@"C:\Test\Series.Title.v01-v03\Series Title v02 (Digital) (RlsGrp)\Series Title 005 (RlsGrp).cbz")]
        [TestCase(@"C:\Test\Series.Title.v01-v03\Volume 2\Series Title 005 (RlsGrp).cbz")]
        [TestCase(@"C:\Test\Series.Title.v01-v03\Volume 2\Scans\Series Title 005 (RlsGrp).cbz")]
        public void should_reject_chapter_numbered_file_mapped_outside_its_volume_folder(string path)
        {
            GivenChapterFileInFolder(path, new Work { VolumeNumber = 1, Number = 5 });

            var result = Subject.IsSatisfiedBy(_localWork, null);

            result.Accepted.Should().BeFalse();
            result.Reason.Should().Be(ImportRejectionReason.MultiVolume);
        }

        [Test]
        public void should_accept_chapter_numbered_file_mapped_to_its_volume_folder()
        {
            GivenChapterFileInFolder(@"C:\Test\Series.Title.v01-v03\Volume 2\Series Title 017 (RlsGrp).cbz", new Work { VolumeNumber = 2, Number = 17 });

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_chapter_numbered_file_without_known_volume()
        {
            GivenChapterFileInFolder(@"C:\Test\Series.Title.v01-v03\Volume 2\Series Title 017 (RlsGrp).cbz", new Work { Number = 17 });

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_not_look_for_volume_folder_above_the_pack()
        {
            GivenChapterFileInFolder(@"C:\Volume 2\Series.Title.v01-v03\Scans\Series Title 005 (RlsGrp).cbz", new Work { VolumeNumber = 1, Number = 5 });

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_dated_file()
        {
            GivenFileName("Series.Title.2024.03.05.Digital-RlsGrp");

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }
    }
}
