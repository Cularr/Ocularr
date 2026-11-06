using FluentAssertions;
using FluentValidation;
using NUnit.Framework;
using NzbDrone.Core.Organizer;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.OrganizerTests
{
    [TestFixture]
    public class FileNameValidationFixture : TestBase
    {
        [Test]
        public void chronological_format_error_should_name_release_date()
        {
            var validator = new InlineValidator<string>();
            validator.RuleFor(x => x).SetValidator(new ValidChronologicalChapterFormatValidator());

            validator.Validate("{Series Title}").Errors.Should().ContainSingle()
                .Which.ErrorMessage.Should().Be("Must contain Release Date OR Volume and Chapter OR Original Title");
        }
    }
}
