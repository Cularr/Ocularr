using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using FluentValidation.TestHelper;
using NUnit.Framework;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Profiles.Delay;
using NzbDrone.Test.Common;
using Ocularr.Api.V1.Profiles.Delay;

namespace NzbDrone.Api.Test.Profiles
{
    [TestFixture]
    public class DelayProfileControllerFixture : TestBase<DelayProfileControllerFixture.TestController>
    {
        public class TestController : DelayProfileController
        {
            public TestController(IDelayProfileService delayProfileService, IDownloadProtocolService downloadProtocolService, DelayProfileTagInUseValidator tagInUseValidator)
                : base(delayProfileService, downloadProtocolService, tagInUseValidator)
            {
            }

            public TestValidationResult<DelayProfileResource> Validate(DelayProfileResource resource)
            {
                return SharedValidator.TestValidate(resource);
            }
        }

        private static readonly DownloadProtocol Suwayomi = new("Suwayomi");

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IDownloadProtocolService>()
                  .Setup(s => s.All())
                  .Returns(new[] { DownloadProtocol.Usenet, DownloadProtocol.Torrent });

            Mocker.GetMock<IDelayProfileService>()
                  .Setup(s => s.All())
                  .Returns(new List<DelayProfile>());
        }

        private TestValidationResult<DelayProfileResource> Validate(DelayProfileResource resource)
        {
            return Subject.Validate(resource);
        }

        private DelayProfileResource Resource(int id, params (DownloadProtocol Protocol, bool Allowed)[] items)
        {
            return new DelayProfileResource
            {
                Id = id,
                Tags = id == 1 ? new HashSet<int>() : new HashSet<int> { 1 },
                Items = items.Select(i => new DelayProfileProtocolItemResource { Protocol = i.Protocol, Allowed = i.Allowed }).ToList()
            };
        }

        [Test]
        public void should_require_one_enabled_protocol()
        {
            Validate(Resource(0, (DownloadProtocol.Usenet, false), (DownloadProtocol.Torrent, false))).ShouldHaveValidationErrorFor(r => r.Items);
        }

        [Test]
        public void should_reject_unknown_protocol()
        {
            Validate(Resource(0, (DownloadProtocol.Usenet, true), (Suwayomi, true))).ShouldHaveValidationErrorFor(r => r.Items);
        }

        [Test]
        public void should_keep_unknown_protocol_of_existing_profile()
        {
            Mocker.GetMock<IDelayProfileService>()
                  .Setup(s => s.Get(2))
                  .Returns(new DelayProfile { Id = 2, Items = new List<DelayProfileProtocolItem> { new() { Protocol = DownloadProtocol.Usenet, Allowed = true }, new() { Protocol = Suwayomi } } });

            Validate(Resource(2, (DownloadProtocol.Usenet, true), (Suwayomi, false))).ShouldNotHaveValidationErrorFor(r => r.Items);
        }

        [Test]
        public void should_check_existing_protocols_when_none_are_sent()
        {
            Mocker.GetMock<IDelayProfileService>()
                  .Setup(s => s.Get(2))
                  .Returns(new DelayProfile { Id = 2, Items = new List<DelayProfileProtocolItem> { new() { Protocol = DownloadProtocol.Usenet, Allowed = false } } });

            Validate(Resource(2)).ShouldHaveValidationErrorFor(r => r.Items);
        }

        [Test]
        public void should_return_schema_with_all_registered_protocols_allowed()
        {
            Mocker.GetMock<IDownloadProtocolService>()
                  .Setup(s => s.All())
                  .Returns(new[] { DownloadProtocol.Usenet, DownloadProtocol.Torrent, Suwayomi });

            var schema = Subject.GetTemplates().Value;

            schema.Tags.Should().BeEmpty();
            schema.Items.Select(i => (i.Protocol, i.Name, i.Allowed, i.Delay))
                  .Should().Equal((DownloadProtocol.Usenet, "Usenet", true, 0), (DownloadProtocol.Torrent, "Torrent", true, 0), (Suwayomi, "Suwayomi", true, 0));
        }
    }
}
