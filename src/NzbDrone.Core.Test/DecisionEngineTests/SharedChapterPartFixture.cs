using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class SharedChapterPartFixture
    {
        private List<ImportResult> _results;

        [SetUp]
        public void Setup()
        {
            var localWork = new LocalWork
            {
                FileChapterInfo = new ParsedWorkInfo { IsChapterPart = true, ChapterPart = 2 },
                Works = new List<Work> { new() { Id = 10, SeriesId = 2 } }
            };

            _results = new List<ImportResult> { new ImportResult(new ImportDecision(localWork), "Rejected") };
        }

        [Test]
        public void should_report_missing_part_when_only_another_series_holds_the_work()
        {
            var files = new List<WorkFile> { new() { SeriesId = 1, IsChapterPart = false } };

            ChapterPartValidator.FindMissingChapterPart(_results, _ => files).Should().NotBeNull();
        }

        [Test]
        public void should_not_report_missing_part_when_the_series_holds_that_part()
        {
            var files = new List<WorkFile> { new() { SeriesId = 2, IsChapterPart = true, ChapterPart = 2 } };

            ChapterPartValidator.FindMissingChapterPart(_results, _ => files).Should().BeNull();
        }
    }
}
