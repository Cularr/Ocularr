using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.ImportLists.Bangumi;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ImportListTests.Bangumi
{
    [TestFixture]
    public class BangumiParserFixture : CoreTest
    {
        private const string Collections = @"{
            ""total"": 194,
            ""limit"": 50,
            ""offset"": 0,
            ""data"": [
                {
                    ""subject_id"": 123478, ""subject_type"": 1, ""rate"": 0, ""type"": 2, ""updated_at"": ""2025-09-21T00:25:15+08:00"", ""private"": false,
                    ""subject"": { ""id"": 123478, ""type"": 1, ""name"": ""ドラえもん 12 (藤子・F・不二雄大全集)"", ""name_cn"": ""哆啦A梦 12 (藤子·F·不二雄大全集)"", ""volumes"": 0, ""eps"": 0, ""date"": ""2011-03-25"" }
                },
                {
                    ""subject_id"": 105850, ""subject_type"": 1, ""rate"": 0, ""type"": 1, ""updated_at"": ""2024-08-03T23:33:37+08:00"", ""private"": false,
                    ""subject"": { ""id"": 105850, ""type"": 1, ""name"": ""エマノン・シリーズ"", ""name_cn"": ""爱玛侬系列"", ""volumes"": 4, ""eps"": 0, ""date"": ""2008-05-20"" }
                }
            ]
        }";

        private const string IndexSubjects = @"{
            ""data"": [
                { ""added_at"": ""2010-06-06T00:16:27+08:00"", ""date"": ""1995-09-01"", ""id"": 6133, ""type"": 1, ""name"": ""新世紀エヴァンゲリオン"", ""name_cn"": ""新世纪福音战士"", ""comment"": """" },
                { ""added_at"": ""2010-06-06T00:27:36+08:00"", ""date"": ""2006-03-25"", ""id"": 6151, ""type"": 1, ""name"": ""新世紀エヴァンゲリオン 碇シンジ育成計画"", ""name_cn"": ""新世纪福音战士 碇真嗣育成计划"", ""comment"": """" }
            ],
            ""total"": 11,
            ""limit"": 50,
            ""offset"": 0
        }";

        private static ImportListResponse GivenResponse(string content)
        {
            var httpRequest = new HttpRequest("https://api.bgm.tv/v0/users/sai/collections");

            return new ImportListResponse(new ImportListRequest(httpRequest), new HttpResponse(httpRequest, new HttpHeader(), content));
        }

        [Test]
        public void should_map_collections_to_bangumi_links()
        {
            var items = new BangumiParser(new BangumiSettings()).ParseResponse(GivenResponse(Collections));

            items.Select(i => i.Title).Should().Equal("ドラえもん 12 (藤子・F・不二雄大全集)", "エマノン・シリーズ");
            items.Select(i => i.ExternalLinks.Single().Name).Should().AllBe("Bangumi");
            items.Select(i => i.ExternalLinks.Single().ExternalId).Should().Equal("123478", "105850");
        }

        [Test]
        public void should_map_index_subjects_to_bangumi_links()
        {
            var items = new BangumiParser(new BangumiSettings { ListType = (int)BangumiListType.Index, IndexId = 2 }).ParseResponse(GivenResponse(IndexSubjects));

            items.Select(i => i.Title).Should().Equal("新世紀エヴァンゲリオン", "新世紀エヴァンゲリオン 碇シンジ育成計画");
            items.Select(i => i.ExternalLinks.Single().Name).Should().AllBe("Bangumi");
            items.Select(i => i.ExternalLinks.Single().ExternalId).Should().Equal("6133", "6151");
        }

        [Test]
        public void should_return_nothing_for_empty_page()
        {
            new BangumiParser(new BangumiSettings()).ParseResponse(GivenResponse(@"{ ""total"": 194, ""limit"": 50, ""offset"": 200, ""data"": [] }")).Should().BeEmpty();
        }
    }
}
