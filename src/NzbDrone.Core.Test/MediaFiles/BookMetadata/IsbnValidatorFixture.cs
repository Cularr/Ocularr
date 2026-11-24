using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.BookMetadata;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.BookMetadata
{
    [TestFixture]
    public class IsbnValidatorFixture : TestBase
    {
        [TestCase("1-937867-52-8", "9781937867522")]
        [TestCase("080442957X", "9780804429573")]
        [TestCase("978-1-302-92899-5", "9781302928995")]
        [TestCase("urn:isbn:9781626920194", "9781626920194")]
        [TestCase("ISBN 979-10-90636-07-1", "9791090636071")]
        public void should_normalise_to_isbn13(string value, string expected)
        {
            IsbnValidator.ToIsbn13(value).Should().Be(expected);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("1-937867-52-9")]
        [TestCase("9781302928997")]
        [TestCase("759606054839")]
        [TestCase("12345678")]
        [TestCase("CVDB145269")]
        public void should_reject_invalid_or_non_isbn(string value)
        {
            IsbnValidator.ToIsbn13(value).Should().BeNull();
        }

        [TestCase("0804429578", false)]
        [TestCase("080442957X", true)]
        public void should_validate_isbn10(string value, bool expected)
        {
            IsbnValidator.IsValidIsbn10(value).Should().Be(expected);
        }

        [TestCase("036000291452", true)]
        [TestCase("96385074", true)]
        [TestCase("036000291453", false)]
        public void should_validate_gtin(string value, bool expected)
        {
            IsbnValidator.IsValidGtin(value).Should().Be(expected);
        }
    }
}
