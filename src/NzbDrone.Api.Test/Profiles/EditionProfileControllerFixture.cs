using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using FluentValidation.TestHelper;
using NUnit.Framework;
using NzbDrone.Core.Profiles.Editions;
using NzbDrone.Test.Common;
using Ocularr.Api.V1.Profiles.Edition;

namespace NzbDrone.Api.Test.Profiles
{
    [TestFixture]
    public class EditionProfileControllerFixture : TestBase<EditionProfileControllerFixture.TestController>
    {
        public class TestController : EditionProfileController
        {
            public TestController(IEditionProfileService editionProfileService)
                : base(editionProfileService)
            {
            }

            public TestValidationResult<EditionProfileResource> Validate(EditionProfileResource resource)
            {
                return SharedValidator.TestValidate(resource);
            }
        }

        private EditionProfileResource _resource;

        [SetUp]
        public void Setup()
        {
            _resource = new EditionProfile { Id = 2, Name = "Profile" }.ToResource();
        }

        [Test]
        public void should_require_name()
        {
            Subject.Validate(_resource).ShouldNotHaveAnyValidationErrors();

            _resource.Name = null;

            Subject.Validate(_resource).ShouldHaveValidationErrorFor(r => r.Name);
        }

        [Test]
        public void should_require_each_criterion_once()
        {
            _resource.Items[0].Type = EditionProfileItemType.Format;

            Subject.Validate(_resource).ShouldHaveValidationErrorFor(r => r.Items);
        }

        [Test]
        public void should_require_one_enabled_criterion()
        {
            _resource.Items.ForEach(i => i.Allowed = false);

            Subject.Validate(_resource).ShouldHaveValidationErrorFor(r => r.Items);
        }

        [TestCase(EditionProfileItemType.Ordering, "sequential", true)]
        [TestCase(EditionProfileItemType.Ordering, "1", false)]
        [TestCase(EditionProfileItemType.Language, "8", true)]
        [TestCase(EditionProfileItemType.Language, "others", true)]
        [TestCase(EditionProfileItemType.Language, "English", false)]
        [TestCase(EditionProfileItemType.Language, "0", false)]
        [TestCase(EditionProfileItemType.Edition, "Omnibus", true)]
        [TestCase(EditionProfileItemType.Edition, " ", false)]
        [TestCase(EditionProfileItemType.Format, "digital", true)]
        [TestCase(EditionProfileItemType.Format, "unknown", false)]
        [TestCase(EditionProfileItemType.MostVolumes, "others", false)]
        public void should_only_accept_known_values(EditionProfileItemType type, string value, bool valid)
        {
            _resource.Items.Single(i => i.Type == type).Values = new List<string> { value };

            Subject.Validate(_resource).IsValid.Should().Be(valid);
        }
    }
}
