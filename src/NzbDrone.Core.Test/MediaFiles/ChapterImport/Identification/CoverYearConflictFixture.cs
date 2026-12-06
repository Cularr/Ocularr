using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Identification
{
    [TestFixture]
    public class CoverYearConflictFixture : CoreTest
    {
        private static readonly Series Series1940 = new() { Title = "Series Title", Year = 1940, OriginalLanguage = Language.English };

        private static LocalWorkEvidence File(string name, int year)
        {
            return new LocalWorkEvidence { Path = "/comics/.unsorted/" + name, Year = year, FileInfo = Parser.Parser.ParsePath(name) };
        }

        private static List<Work> Works(string releaseDate)
        {
            return new List<Work> { new Work { Number = 2, ReleaseDate = releaseDate } };
        }

        [Test]
        public void should_flag_cover_year_conflict_with_work_release_year()
        {
            SeriesDistanceCalculator.CoverYearConflicts(File("Series Title 002 (2016) (Digital).cbz", 2016), Works("1940-07"), Series1940).Should().BeTrue();
        }

        [Test]
        public void should_not_flag_cover_year_one_year_off()
        {
            SeriesDistanceCalculator.CoverYearConflicts(File("Series Title 002 (1941).cbz", 1941), Works("1940-12"), Series1940).Should().BeFalse();
        }

        [Test]
        public void should_keep_run_spanning_decades()
        {
            SeriesDistanceCalculator.CoverYearConflicts(File("Series Title 713 (2011).cbz", 2011), Works("2011-10"), Series1940).Should().BeFalse();
        }

        [Test]
        public void should_not_flag_translated_volume_with_edition_year()
        {
            var series = new Series { Title = "Series Title", Year = 1997, OriginalLanguage = Language.Japanese };
            var works = new List<Work> { new Work { VolumeNumber = 1, ReleaseDate = "1997-12-24" } };

            SeriesDistanceCalculator.CoverYearConflicts(File("Series Title v01 (2003) (Digital).cbz", 2003), works, series).Should().BeFalse();
        }

        [Test]
        public void should_not_flag_without_cover_year()
        {
            var file = new LocalWorkEvidence { Path = "/comics/Series Title (1940-2011) 002.cbz", FileInfo = Parser.Parser.ParsePath("Series Title (1940-2011) 002.cbz") };

            SeriesDistanceCalculator.CoverYearConflicts(file, Works("1940-07"), Series1940).Should().BeFalse();
        }
    }
}
