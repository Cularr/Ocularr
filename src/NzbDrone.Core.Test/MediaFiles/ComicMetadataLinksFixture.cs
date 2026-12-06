using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicMetadataLinksFixture : TestBase
    {
        private static ComicMetadata Metron(string source, string seriesId, bool primary = true)
        {
            return new ComicMetadata
            {
                MetronInfo = new MetronInfoModel
                {
                    Ids = new List<MetronInfoId> { new MetronInfoId { Source = source, Value = "999", IsPrimary = primary } },
                    Series = new MetronInfoSeries { Id = seriesId }
                }
            };
        }

        [Test]
        public void should_read_series_id_from_metron_info()
        {
            ComicMetadataLinks.Read(Metron("Metron", "2185")).Should().ContainSingle().Which.Should().BeEquivalentTo(new { Name = "Metron", ExternalId = "2185" });
        }

        [Test]
        public void should_ignore_metron_series_id_without_primary_source()
        {
            ComicMetadataLinks.Read(Metron("Comic Vine", "2185", false)).Should().BeEmpty();
        }

        [Test]
        public void should_read_web_links_from_comic_info()
        {
            var metadata = new ComicMetadata { ComicInfo = new ComicInfoModel { Web = "https://metron.cloud/issue/seriestitle-2012-1/ https://example.org/series/AbC https://example.org/series/abc https://metron.cloud/issue/seriestitle-2012-1/" } };

            ComicMetadataLinks.Read(metadata).Select(l => l.Url).Should().Equal("https://metron.cloud/issue/seriestitle-2012-1/", "https://example.org/series/AbC", "https://example.org/series/abc");
        }

        [TestCase("Tagged with ComicTagger 1.3.2a5 using info from Comic Vine on 2022-04-16 15:52:26. [Issue ID 140529]", "140529")]
        [TestCase("Tagged with comicbox dev on 1970-01-01T00:00:00 [Issue ID 145269] urn:comicvine:4000-145269", "145269")]
        [TestCase("Scraped metadata from ComicVine [CVDB38957] on 2013.10.05 - 18:10:22.", "38957")]
        [TestCase("Exported by Kapowarr. [CVID 4000-38957]", "38957")]
        [TestCase("Exported by Kapowarr. [CVID 4000-38957,4000-38958]", "38957")]
        public void should_read_comicvine_issue_id_from_notes(string notes, string issueId)
        {
            var metadata = new ComicMetadata { ComicInfo = new ComicInfoModel { Notes = notes } };

            ComicMetadataLinks.Read(metadata).Should().ContainSingle().Which.Should().BeEquivalentTo(new { Name = (string)null, ExternalId = (string)null, Url = $"https://comicvine.gamespot.com/issue/4000-{issueId}/" });
        }

        [TestCase("Tagged with ComicTagger 1.6.0 using info from Metron on 2024-05-01 10:00:00. [Issue ID 140529]")]
        [TestCase("Tagged with comicbox dev on 1970-01-01T00:00:00 [Issue ID 145269]")]
        public void should_not_read_issue_id_from_other_sources(string notes)
        {
            var metadata = new ComicMetadata { ComicInfo = new ComicInfoModel { Notes = notes } };

            ComicMetadataLinks.Read(metadata).Should().BeEmpty();
        }

        [Test]
        public void should_not_repeat_issue_from_notes_already_in_web()
        {
            var metadata = new ComicMetadata
            {
                ComicInfo = new ComicInfoModel
                {
                    Web = "https://comicvine.gamespot.com/seriestitle-1/4000-140529/",
                    Notes = "Tagged with ComicTagger 1.3.2a5 using info from Comic Vine on 2022-04-16 15:52:26. [Issue ID 140529]"
                }
            };

            ComicMetadataLinks.Read(metadata).Select(l => l.Url).Should().Equal("https://comicvine.gamespot.com/seriestitle-1/4000-140529/");
        }

        [Test]
        public void should_return_nothing_without_metadata()
        {
            ComicMetadataLinks.Read(new ComicMetadata()).Should().BeEmpty();
        }
    }
}
