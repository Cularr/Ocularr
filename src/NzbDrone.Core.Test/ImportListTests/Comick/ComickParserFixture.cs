using System;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.ImportLists.Comick;
using NzbDrone.Core.ImportLists.Exceptions;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ImportListTests.Comick
{
    [TestFixture]
    public class ComickParserFixture : CoreTest
    {
        private const string Library = @"{
            ""data"": [
                { ""hid"": ""rXYgRqhf"", ""title"": ""Chainsaw Man"", ""slug"": ""02-chainsaw-man"", ""media_type"": ""manga"", ""status"": 1, ""status_name"": ""reading"", ""rating"": 9, ""progress"": null },
                { ""hid"": ""_dVR_zx9"", ""title"": ""Solo"", ""slug"": ""00-solo"", ""media_type"": ""manga"", ""status"": 5, ""status_name"": ""plan_to_read"", ""rating"": null, ""progress"": null },
                { ""hid"": ""ICqAPx8f"", ""title"": ""Chainsaw Man (Official Colored)"", ""slug"": ""03-chainsaw-man-digital-colored-comics"", ""media_type"": ""manga"", ""status"": 2, ""status_name"": ""completed"", ""rating"": 6.5, ""progress"": null }
            ],
            ""next_cursor"": ""opaque-cursor""
        }";

        private static ImportListResponse GivenResponse(string content)
        {
            var httpRequest = new HttpRequest("https://api.comick.dev/integrations/v1/me/library");

            return new ImportListResponse(new ImportListRequest(httpRequest), new HttpResponse(httpRequest, new HttpHeader(), content));
        }

        [Test]
        public void should_map_library_entries_to_comick_links()
        {
            var parser = new ComickParser(new ComickSettings());

            var items = parser.ParseResponse(GivenResponse(Library));

            items.Select(i => i.Title).Should().Equal("Chainsaw Man", "Solo", "Chainsaw Man (Official Colored)");
            items.Select(i => i.ExternalLinks.Single().Name).Should().AllBe("Comick");
            items.Select(i => i.ExternalLinks.Single().ExternalId).Should().Equal("rXYgRqhf", "_dVR_zx9", "ICqAPx8f");
            parser.NextCursor.Should().Be("opaque-cursor");
        }

        [Test]
        public void should_skip_entries_below_minimum_rating()
        {
            var parser = new ComickParser(new ComickSettings { MinimumRating = 7 });

            var items = parser.ParseResponse(GivenResponse(Library));

            items.Select(i => i.ExternalLinks.Single().ExternalId).Should().Equal("rXYgRqhf");
        }

        [Test]
        public void should_return_nothing_for_empty_library()
        {
            var parser = new ComickParser(new ComickSettings());

            parser.ParseResponse(GivenResponse("{ \"data\": [], \"next_cursor\": null }")).Should().BeEmpty();
            parser.NextCursor.Should().BeNull();
        }

        [Test]
        public void should_throw_for_non_json_response()
        {
            var parser = new ComickParser(new ComickSettings());

            Action act = () => parser.ParseResponse(GivenResponse("<!DOCTYPE html><html><head><title>Just a moment...</title></head></html>"));

            act.Should().Throw<ImportListException>();
        }
    }
}
