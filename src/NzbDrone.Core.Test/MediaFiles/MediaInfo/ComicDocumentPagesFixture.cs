using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles.MediaInfo
{
    [TestFixture]
    public class ComicDocumentPagesFixture : CoreTest
    {
        private static ComicDocument<int> Document(bool hasBodyText, params int[] images)
        {
            return new ComicDocument<int>(images, hasBodyText);
        }

        [Test]
        public void should_count_document_with_text_and_several_images_as_one_page()
        {
            var pages = new List<ComicDocument<int>> { Document(false, 1), Document(true, 2, 3, 4), Document(false, 5) }.ToPages();

            pages.PageCount.Should().Be(3);
            pages.Samples.Should().Equal(1, 5);
        }

        [Test]
        public void should_count_every_image_of_document_without_text()
        {
            var pages = new List<ComicDocument<int>> { Document(false, 1, 2, 3) }.ToPages();

            pages.PageCount.Should().Be(3);
            pages.Samples.Should().Equal(1, 2, 3);
        }

        [Test]
        public void should_sample_fragments_when_every_document_is_a_converted_page()
        {
            var pages = new List<ComicDocument<int>> { Document(true, 1, 2), Document(true, 3, 4) }.ToPages();

            pages.PageCount.Should().Be(2);
            pages.Samples.Should().Equal(1, 2, 3, 4);
        }

        [Test]
        public void should_count_every_image_when_book_has_only_one_document()
        {
            var pages = new List<ComicDocument<int>> { Document(true, 1, 2, 3), Document(true) }.ToPages();

            pages.PageCount.Should().Be(3);
            pages.Samples.Should().Equal(1, 2, 3);
        }

        [Test]
        public void should_count_single_image_documents_with_text_as_one_page_each()
        {
            var pages = new List<ComicDocument<int>> { Document(true, 1), Document(false, 2) }.ToPages();

            pages.PageCount.Should().Be(2);
            pages.Samples.Should().Equal(1, 2);
        }

        [Test]
        public void should_skip_documents_without_images_and_sample_repeated_images_once()
        {
            var pages = new List<ComicDocument<int>> { Document(true), Document(false, 1), Document(false, 1), Document(false, 2) }.ToPages();

            pages.PageCount.Should().Be(3);
            pages.Samples.Should().Equal(1, 2);
        }
    }
}
