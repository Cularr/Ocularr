using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles.ChapterImport.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Specifications
{
    [TestFixture]
    public class FullVolumeSpecificationFixture : CoreTest<FullVolumeSpecification>
    {
        private LocalChapter _localChapter;

        [SetUp]
        public void Setup()
        {
            _localChapter = new LocalChapter
            {
                Path = @"C:\Test\30 Rock\30.rock.s01e01.avi".AsOsAgnostic(),
                Size = 100,
                Series = Builder<Series>.CreateNew().Build(),
                FileChapterInfo = new ParsedChapterInfo
                                    {
                                        FullVolume = false
                                    }
            };
        }

        [Test]
        public void should_return_true_if_no_fileinfo_available()
        {
            _localChapter.FileChapterInfo = null;
            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_when_file_contains_the_full_volume()
        {
            _localChapter.FileChapterInfo.FullVolume = true;

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_when_file_does_not_contain_the_full_volume()
        {
            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeTrue();
        }
    }
}
