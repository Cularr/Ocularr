using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Validation.Paths;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.ValidationTests
{
    public class ReservedFolderValidatorFixture : CoreTest<ReservedFolderValidator>
    {
        private TestValidator<Series> _validator;

        [SetUp]
        public void Setup()
        {
            _validator = new TestValidator<Series>
                            {
                                v => v.RuleFor(s => s.Path).SetValidator(Subject)
                            };
        }

        [TestCase(@"C:\Comics\.ignore\Series Title")]
        [TestCase(@"C:\Comics\.unsorted\Series Title")]
        [TestCase(@"C:\Comics\.Unsorted")]
        [TestCase(@"C:\Comics\.IGNORE\Series Title\Volume 1")]
        public void should_not_be_valid_inside_reserved_folder(string path)
        {
            var series = Builder<Series>.CreateNew().With(s => s.Path = path.AsOsAgnostic()).Build();

            _validator.Validate(series).IsValid.Should().BeFalse();
        }

        [TestCase(@"C:\Comics\Series Title")]
        [TestCase(@"C:\Comics\.ignored\Series Title")]
        [TestCase(@"C:\Comics\Series Title.unsorted")]
        public void should_be_valid_outside_reserved_folders(string path)
        {
            var series = Builder<Series>.CreateNew().With(s => s.Path = path.AsOsAgnostic()).Build();

            _validator.Validate(series).IsValid.Should().BeTrue();
        }
    }
}
