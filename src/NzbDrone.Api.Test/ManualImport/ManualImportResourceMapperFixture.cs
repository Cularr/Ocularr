using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.MediaFiles.ChapterImport.Manual;
using Ocularr.Api.V1.ManualImport;

namespace NzbDrone.Api.Test.ManualImport
{
    [TestFixture]
    public class ManualImportResourceMapperFixture
    {
        [Test]
        public void should_map_chapter_part()
        {
            var resource = new ManualImportItem { Path = "/downloads/Series Title v01 Ch.001.Part.2.of.3.cbz", IsChapterPart = true, ChapterPart = 2, ChapterPartTotal = 3 }.ToResource();

            resource.IsChapterPart.Should().BeTrue();
            resource.ChapterPart.Should().Be(2);
            resource.ChapterPartTotal.Should().Be(3);
        }

        [Test]
        public void should_map_series_match()
        {
            var match = new LocalSeriesGroup("key", new List<LocalWorkEvidence>())
            {
                Decision = IdentificationDecision.NeedsReview,
                Distance = new Distance(),
                Reasons = new List<string> { "page count 96 vs 180" }
            };

            match.Distance.Add("title", 0.2);

            var resource = new ManualImportItem { Path = "/downloads/x.cbz", SeriesMatch = match }.ToResource();

            resource.SeriesMatch.Decision.Should().Be(IdentificationDecision.NeedsReview);
            resource.SeriesMatch.Distance.Should().BeApproximately(0.2, 0.0001);
            resource.SeriesMatch.Reasons.Should().Equal("page count 96 vs 180");
        }

        [Test]
        public void should_not_map_missing_series_match()
        {
            new ManualImportItem { Path = "/downloads/x.cbz" }.ToResource().SeriesMatch.Should().BeNull();
        }
    }
}
