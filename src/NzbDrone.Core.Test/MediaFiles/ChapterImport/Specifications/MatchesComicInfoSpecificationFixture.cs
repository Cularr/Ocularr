using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.ChapterImport.Specifications;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Specifications
{
    [TestFixture]
    public class MatchesComicInfoSpecificationFixture : CoreTest<MatchesComicInfoSpecification>
    {
        private LocalWork _localWork;

        [SetUp]
        public void Setup()
        {
            _localWork = new LocalWork
            {
                FileChapterInfo = new ParsedWorkInfo { AbsoluteChapterNumbers = [12] },
                MediaInfo = new ComicMediaInfoModel { Number = "12" }
            };
        }

        [TestCase("7")]
        [TestCase("-1")]
        public void should_reject_when_comic_info_number_differs_from_file_name(string number)
        {
            _localWork.MediaInfo.Number = number;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeFalse();
        }

        [TestCase("12")]
        [TestCase("012")]
        [TestCase(" 12.0 ")]
        public void should_accept_when_comic_info_number_matches_file_name(string number)
        {
            _localWork.MediaInfo.Number = number;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [TestCase("12.1")]
        [TestCase("12")]
        public void should_accept_matching_chapter_part(string number)
        {
            _localWork.FileChapterInfo = new ParsedWorkInfo { ChapterNumbers = [12], IsChapterPart = true, IsDecimalChapterPart = true, ChapterPart = 1 };
            _localWork.MediaInfo.Number = number;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_other_chapter_part()
        {
            _localWork.FileChapterInfo = new ParsedWorkInfo { ChapterNumbers = [12], IsChapterPart = true, IsDecimalChapterPart = true, ChapterPart = 1 };
            _localWork.MediaInfo.Number = "12.2";

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_reject_other_published_decimal_chapter()
        {
            _localWork.FileChapterInfo = new ParsedWorkInfo { ChapterNumbers = [700.1m] };
            _localWork.MediaInfo.Number = "700.2";

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_accept_published_decimal_chapter()
        {
            _localWork.FileChapterInfo = new ParsedWorkInfo { ChapterNumbers = [700.1m] };
            _localWork.MediaInfo.Number = "700.1";

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_matching_fraction()
        {
            _localWork.FileChapterInfo = new ParsedWorkInfo { AbsoluteChapterNumbers = [13.5m] };
            _localWork.MediaInfo.Number = "13½";

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_comic_info_number_inside_file_range()
        {
            _localWork.FileChapterInfo = new ParsedWorkInfo { ChapterNumbers = [1, 2, 3, 4, 5] };
            _localWork.MediaInfo.Number = "3";

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_when_file_name_has_no_number()
        {
            _localWork.FileChapterInfo = new ParsedWorkInfo();
            _localWork.MediaInfo.Number = "7";

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_volume_file()
        {
            _localWork.FileChapterInfo = new ParsedWorkInfo { VolumeNumbers = [3] };
            _localWork.MediaInfo.Number = "7";

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_without_file_chapter_info()
        {
            _localWork.FileChapterInfo = null;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [TestCase("Annual 3")]
        [TestCase("")]
        [TestCase(null)]
        public void should_accept_when_comic_info_number_is_not_a_number(string number)
        {
            _localWork.MediaInfo.Number = number;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_without_media_info()
        {
            _localWork.MediaInfo = null;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }
    }
}
