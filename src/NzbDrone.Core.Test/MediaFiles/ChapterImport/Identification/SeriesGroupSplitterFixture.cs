using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Identification
{
    [TestFixture]
    public class SeriesGroupSplitterFixture : CoreTest<SeriesIdentificationService>
    {
        private readonly Dictionary<int, CandidateSeries> _runs = new();

        [SetUp]
        public void Setup()
        {
            _runs.Clear();

            foreach (var year in new[] { 1940, 2011, 2016 })
            {
                _runs[year] = new CandidateSeries(new Series { Title = "Series Title", Year = year, FirstReleased = new DateTime(year, 4, 1) })
                {
                    MappedWorks = new Dictionary<string, List<Work>>()
                };
            }
        }

        private LocalWorkEvidence GivenFile(string name, int coverYear, int number, int workYear = 0)
        {
            var file = new LocalWorkEvidence { Path = "/comics/.unsorted/" + name, Year = coverYear, Number = number.ToString(), FileInfo = Parser.Parser.ParsePath(name) };

            foreach (var run in _runs)
            {
                run.Value.MappedWorks[file.Path] = new List<Work> { new Work { Number = number, ReleaseDate = $"{(run.Key == 1940 && workYear > 0 ? workYear : run.Key + ((number - 1) / 12))}-06" } };
            }

            return file;
        }

        private List<LocalSeriesGroup> Split(params LocalWorkEvidence[] files)
        {
            var group = new LocalSeriesGroup("title:seriestitle", files.ToList());
            Action<LocalSeriesGroup> identify = g => Subject.Decide(g, _runs.Values.ToList());

            identify(group);

            return SeriesGroupSplitter.Split(group, identify);
        }

        [Test]
        public void should_split_file_whose_cover_year_conflicts_with_identified_series()
        {
            var groups = Split(GivenFile("Series Title 001 (1940).cbz", 1940, 1), GivenFile("Series Title 002 (2016) (Digital).cbz", 2016, 2));

            groups.Select(g => (g.Key, g.Candidate.Series.Year, g.Files.Count)).Should().BeEquivalentTo(new[] { ("title:seriestitle~1940", 1940, 1), ("title:seriestitle~2016", 2016, 1) });
        }

        [Test]
        public void should_split_three_runs_of_one_title()
        {
            var groups = Split(GivenFile("Series Title 001 (1940).cbz", 1940, 1), GivenFile("Series Title 001 (2011) (Digital).cbz", 2011, 1), GivenFile("Series Title 001 (2016) (Digital).cbz", 2016, 1));

            groups.Select(g => g.Candidate.Series.Year).Should().BeEquivalentTo(new[] { 1940, 2011, 2016 });
        }

        [Test]
        public void should_give_every_part_its_own_key()
        {
            var groups = Split(GivenFile("Series Title 001 (1940).cbz", 1940, 1), GivenFile("Series Title 005 (2012) (Digital).cbz", 2012, 5), GivenFile("Series Title 001 (2016) (Digital).cbz", 2016, 1));

            groups.Should().HaveCount(3);
            groups.Select(g => g.Key).Should().OnlyHaveUniqueItems();
        }

        [Test]
        public void should_keep_run_spanning_decades_together()
        {
            var groups = Split(GivenFile("Series Title 001 (1940).cbz", 1940, 1), GivenFile("Series Title 713 (2011).cbz", 2011, 713, 2011));

            groups.Should().ContainSingle().Which.Files.Should().HaveCount(2);
        }

        [Test]
        public void should_not_split_when_every_file_conflicts()
        {
            _runs.Remove(2016);
            _runs.Remove(2011);

            Split(GivenFile("Series Title 002 (2016) (Digital).cbz", 2016, 2)).Should().ContainSingle();
        }

        [Test]
        public void should_not_split_without_mapped_works()
        {
            var first = GivenFile("Series Title 001 (1940).cbz", 1940, 1);
            var other = GivenFile("Series Title 002 (2016) (Digital).cbz", 2016, 2);
            _runs.Values.ToList().ForEach(r => r.MappedWorks = null);

            Split(first, other).Should().ContainSingle();
        }
    }
}
