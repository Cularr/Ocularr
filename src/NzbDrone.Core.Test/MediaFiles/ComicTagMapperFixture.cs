using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicTagMapperFixture : CoreTest<ComicTagMapper>
    {
        [Test]
        public void should_round_trip_comic_info_fields()
        {
            var comicInfo = new ComicInfoModel
            {
                Series = "Series Title",
                Number = "3",
                Volume = 1,
                Title = "Chapter 3",
                Summary = "Summary",
                Writer = "Moon K. Avenue",
                LanguageISO = "en",
                GTIN = "9781607066019",
                Count = 9,
                CommunityRating = 4.5m
            };

            var result = Subject.ToComicInfo(Subject.FromComicInfo(comicInfo), null, ComicTagMapper.SpaceSeparator);

            result.Should().BeEquivalentTo(comicInfo);
        }

        [Test]
        public void should_keep_pages_and_unknown_elements_of_existing_comic_info()
        {
            var existing = new ComicInfoModel
            {
                Pages = new List<ComicPageInfo> { new() { Image = 0, Type = ComicPageType.FrontCover } },
                OtherElements = new List<XElement> { new("Custom", "value") }
            };

            var result = Subject.ToComicInfo(new ComicTag { Series = "Series Title" }, existing, ComicTagMapper.SpaceSeparator);

            result.Pages.Should().BeSameAs(existing.Pages);
            result.OtherElements.Should().BeSameAs(existing.OtherElements);
        }

        [TestCase("https://a.example/1 https://b.example/2")]
        [TestCase("https://a.example/1,https://b.example/2")]
        [TestCase("https://a.example/1, https://b.example/2")]
        public void should_read_links_separated_by_spaces_or_commas(string web)
        {
            Subject.FromComicInfo(new ComicInfoModel { Web = web }).Links
                   .Should().Equal("https://a.example/1", "https://b.example/2");
        }

        [Test]
        public void should_read_only_urls_of_web_as_links()
        {
            Subject.FromComicInfo(new ComicInfoModel { Web = "Source: https://a.example/1" }).Links
                   .Should().Equal("https://a.example/1");
        }

        [TestCase(" ", "https://a.example/1 https://b.example/2")]
        [TestCase(",", "https://a.example/1,https://b.example/2")]
        public void should_join_links_with_separator(string separator, string expected)
        {
            var tag = new ComicTag { Links = new() { "https://a.example/1", "https://b.example/2" } };

            Subject.ToComicInfo(tag, null, separator).Web.Should().Be(expected);
        }

        [Test]
        public void should_not_write_empty_links()
        {
            Subject.ToComicInfo(new ComicTag(), null, ComicTagMapper.SpaceSeparator).Web.Should().BeNull();
        }

        [Test]
        public void should_read_every_metron_info_url_as_link()
        {
            Mocker.SetConstant<IMetronInfoMapper>(new MetronInfoMapper());
            Mocker.SetConstant<IMarkdownTextConverter>(new MarkdownTextConverter());
            var metronInfo = new MetronInfoModel
            {
                Urls = new List<MetronInfoUrl> { new() { Url = "https://a.example/1", IsPrimary = true }, new() { Url = "https://b.example/2" } }
            };

            Subject.FromMetronInfo(metronInfo).Links.Should().Equal("https://a.example/1", "https://b.example/2");
        }

        [Test]
        public void should_write_links_and_plain_series_summary_to_metron_info()
        {
            Mocker.SetConstant<IMetronInfoMapper>(new MetronInfoMapper());
            Mocker.SetConstant<IMarkdownTextConverter>(new MarkdownTextConverter());
            var tag = new ComicTag { Series = "Series Title", Links = new() { "https://a.example/1", "https://b.example/2" } };

            var metronInfo = Subject.ToMetronInfo(tag, new Series { Overview = "**Series Title** is a story." });

            metronInfo.Urls.Select(u => (u.Url, u.IsPrimary)).Should().Equal(("https://a.example/1", true), ("https://b.example/2", false));
            metronInfo.Series.Summary.Should().Be("Series Title is a story.");
        }
    }
}
