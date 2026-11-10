using FluentValidation.TestHelper;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Languages;
using Ocularr.Api.V1.Settings;

namespace NzbDrone.Api.Test.Settings
{
    [TestFixture]
    public class MetadataSourceSettingsControllerFixture
    {
        private class TestController : MetadataSourceSettingsController
        {
            public TestController()
                : base(new Mock<IConfigFileProvider>().Object, new Mock<IConfigService>().Object)
            {
            }

            public TestValidationResult<MetadataSourceSettingsResource> Validate(MetadataSourceSettingsResource resource)
            {
                return SharedValidator.TestValidate(resource);
            }
        }

        [TestCase(ContentRatingLevel.Safe)]
        [TestCase(ContentRatingLevel.Pornographic)]
        public void should_accept_known_content_rating(ContentRatingLevel level)
        {
            var resource = new MetadataSourceSettingsResource { PreferredMetadataLanguage = (int)Language.English, MaxContentRating = level };

            new TestController().Validate(resource).ShouldNotHaveValidationErrorFor(r => r.MaxContentRating);
        }

        [TestCase(-1)]
        [TestCase(4)]
        public void should_reject_unknown_content_rating(int level)
        {
            var resource = new MetadataSourceSettingsResource { PreferredMetadataLanguage = (int)Language.English, MaxContentRating = (ContentRatingLevel)level };

            new TestController().Validate(resource).ShouldHaveValidationErrorFor(r => r.MaxContentRating);
        }
    }
}
