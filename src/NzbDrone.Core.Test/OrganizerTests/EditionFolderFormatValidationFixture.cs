using FluentAssertions;
using FluentValidation;
using NUnit.Framework;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.OrganizerTests
{
    [TestFixture]
    public class EditionFolderFormatValidationFixture : CoreTest
    {
        [TestCase("{Edition Full}", true)]
        [TestCase("{Series Title} ({Edition-Language})", true)]
        [TestCase("{Edition.Name}", true)]
        [TestCase("{Series Title}", false)]
        [TestCase("Edition", false)]
        [TestCase("", false)]
        public void should_require_an_edition_token(string format, bool valid)
        {
            var validator = new InlineValidator<NamingConfig>();
            validator.RuleFor(c => c.EditionFolderFormat).ValidEditionFolderFormat();

            validator.Validate(new NamingConfig { EditionFolderFormat = format }).IsValid.Should().Be(valid);
        }
    }
}
