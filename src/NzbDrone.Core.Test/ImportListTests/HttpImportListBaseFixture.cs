using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NLog;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.ImportLists.Kitsu;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ImportListTests
{
    [TestFixture]
    public class HttpImportListBaseFixture : CoreTest<HttpImportListBaseFixture.TestImportList>
    {
        [SetUp]
        public void Setup()
        {
            Subject.Definition = new ImportListDefinition
            {
                Settings = new KitsuSettings { Username = "user" }
            };

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Execute(It.IsAny<HttpRequest>()))
                  .Returns<HttpRequest>(r => new HttpResponse(r, new HttpHeader(), "{}"));
        }

        [Test]
        public void should_warn_when_test_returns_only_invalid_items()
        {
            Subject.Items = new List<ImportListItemInfo> { new() };

            var result = Subject.Test();

            result.Errors.Should().ContainSingle(e => e.ErrorMessage.StartsWith("No results were returned"));
        }

        [Test]
        public void should_pass_test_when_a_valid_item_is_returned()
        {
            Subject.Items = new List<ImportListItemInfo> { new(), new() { Title = "Series Title" } };

            Subject.Test().Errors.Should().BeEmpty();
        }

        [Test]
        public void should_remove_duplicate_items_by_title_and_links()
        {
            ImportListItemInfo Item(string title, string id)
            {
                return new ImportListItemInfo { Title = title, ExternalLinks = new List<ExternalLink> { new() { Name = "Kitsu", ExternalId = id } } };
            }

            Subject.Items = new List<ImportListItemInfo> { Item("Series", "1"), Item("Series", "1"), Item("Series", "2") };

            Subject.Fetch().Series.Select(s => s.ExternalLinks.Single().ExternalId).Should().Equal("1", "2");
        }

        public class TestImportList : HttpImportListBase<KitsuSettings>
        {
            public TestImportList(IHttpClient httpClient, IImportListStatusService importListStatusService, IConfigService configService, IParsingService parsingService, ILocalizationService localizationService, Logger logger)
                : base(httpClient, importListStatusService, configService, parsingService, localizationService, logger)
            {
            }

            public List<ImportListItemInfo> Items { get; set; } = new();

            public override string Name => "Test";
            public override ImportListType ListType => ImportListType.Other;
            public override TimeSpan MinRefreshInterval => TimeSpan.FromHours(6);

            public override IImportListRequestGenerator GetRequestGenerator()
            {
                return new TestRequestGenerator();
            }

            public override IParseImportListResponse GetParser()
            {
                return new TestParser(Items);
            }
        }

        private class TestRequestGenerator : IImportListRequestGenerator
        {
            public ImportListPageableRequestChain GetListItems()
            {
                var chain = new ImportListPageableRequestChain();

                chain.Add(new[] { new ImportListRequest("https://example.org/list", HttpAccept.Json) });

                return chain;
            }
        }

        private class TestParser : IParseImportListResponse
        {
            private readonly List<ImportListItemInfo> _items;

            public TestParser(List<ImportListItemInfo> items)
            {
                _items = items;
            }

            public IList<ImportListItemInfo> ParseResponse(ImportListResponse importListResponse)
            {
                return _items.ToList();
            }
        }
    }
}
