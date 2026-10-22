using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.ImportLists.Comick;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ImportListTests.Comick
{
    [TestFixture]
    public class ComickRequestGeneratorFixture : CoreTest<ComickRequestGenerator>
    {
        private Queue<string> _cursors;

        [SetUp]
        public void Setup()
        {
            _cursors = new Queue<string>();

            Subject.Settings = new ComickSettings
            {
                AccessToken = "access",
                ListStatus = (int)ComickStatus.All
            };
            Subject.NextCursor = () => _cursors.Count > 0 ? _cursors.Dequeue() : null;
        }

        private List<string> Urls()
        {
            return Subject.GetListItems().GetAllTiers().First().Select(r => Uri.UnescapeDataString(r.HttpRequest.Url.FullUri)).ToList();
        }

        [Test]
        public void should_request_manga_library_with_bearer_token()
        {
            var request = Subject.GetListItems().GetAllTiers().First().First().HttpRequest;

            request.Url.FullUri.Should().Be("https://api.comick.dev/integrations/v1/me/library?media_type=manga&limit=100");
            request.Headers["Authorization"].Should().Be("Bearer access");
            request.Headers["Accept"].Should().Contain("application/json");
        }

        [Test]
        public void should_filter_status_unless_all()
        {
            Subject.Settings.ListStatus = (int)ComickStatus.PlanToRead;

            Urls().First().Should().Contain("status=5");
        }

        [Test]
        public void should_follow_cursor_until_last_page()
        {
            _cursors.Enqueue("c2");
            _cursors.Enqueue("c3");

            var urls = Urls();

            urls.Should().HaveCount(3);
            urls[0].Should().NotContain("cursor=");
            urls[1].Should().EndWith("cursor=c2");
            urls[2].Should().EndWith("cursor=c3");
        }

        [Test]
        public void should_follow_cursor_past_ten_pages()
        {
            for (var i = 2; i <= 12; i++)
            {
                _cursors.Enqueue($"c{i}");
            }

            Urls().Should().HaveCount(12);
        }

        [Test]
        public void should_stop_when_cursor_repeats()
        {
            _cursors.Enqueue("c2");
            _cursors.Enqueue("c2");

            Urls().Should().HaveCount(2);
        }
    }
}
