using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Profiles.Editions;
using Ocularr.Api.V1.Profiles.Edition;

namespace NzbDrone.Api.Test.Profiles
{
    [TestFixture]
    public class EditionProfileResourceMapperFixture
    {
        [Test]
        public void should_keep_every_field_when_mapping()
        {
            var profile = new EditionProfile { Id = 2, Name = "Profile" };
            profile.Items[1].Monitor = EditionProfileMonitor.OneForEach;
            profile.Items[2].Allowed = false;

            profile.ToResource().ToModel().Should().BeEquivalentTo(profile, o => o.WithStrictOrdering());
        }
    }
}
