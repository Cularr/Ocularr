using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Identification
{
    [TestFixture]
    public class WorkGroupingServiceFixture : CoreTest<WorkGroupingService>
    {
        private static LocalWorkEvidence File(string folder, string name, string tagSeries = null, string metronId = null)
        {
            var path = Path.Combine(folder.AsOsAgnostic(), name);
            var evidence = new LocalWorkEvidence
            {
                Path = path,
                SeriesTitle = tagSeries,
                FolderTitle = Path.GetFileName(Path.GetDirectoryName(path)),
                FileInfo = Parser.Parser.ParsePath(name) ?? Parser.Parser.ParseVolumeTitle(name)
            };

            if (metronId != null)
            {
                evidence.Links.Add(new ExternalLink { Name = "Metron", ExternalId = metronId });
            }

            return evidence;
        }

        private List<List<string>> Group(params LocalWorkEvidence[] files)
        {
            return Subject.GroupFiles(files.ToList())
                          .Select(g => g.Files.Select(f => Path.GetFileName(f.Path)).OrderBy(n => n).ToList())
                          .OrderBy(g => g.First())
                          .ToList();
        }

        [Test]
        public void should_group_one_folder_of_one_series()
        {
            var groups = Group(File("/unsorted/Series Title", "Series Title 001.cbz", "Series Title"),
                               File("/unsorted/Series Title", "Series Title 002.cbz", "Series Title"),
                               File("/unsorted/Series Title", "Series Title 003.cbz", "Series Title"),
                               File("/unsorted/Series Title", "Series Title 004.cbz"));

            groups.Should().ContainSingle().Which.Should().HaveCount(4);
        }

        [Test]
        public void should_join_close_file_title_to_folder_majority()
        {
            var groups = Group(File("/unsorted/Series Title", "A Series Title's Life v01.cbz", "A Series Title's Life"),
                               File("/unsorted/Series Title", "A Series Title's Life v02.cbz", "A Series Title's Life"),
                               File("/unsorted/Series Title", "A Series Title's Life v03.cbz", "A Series Title's Life"),
                               File("/unsorted/Series Title", "Series Title's Life v04.cbz"));

            groups.Should().ContainSingle();
        }

        [Test]
        public void should_not_join_other_run_year_to_folder_majority()
        {
            var groups = Group(File("/unsorted/Series Title", "Series Title (2011) 001.cbz"),
                               File("/unsorted/Series Title", "Series Title (2011) 002.cbz"),
                               File("/unsorted/Series Title", "Series Title (2011) 003.cbz"),
                               File("/unsorted/Series Title", "Series Title (2016) 001.cbz"));

            groups.Should().HaveCount(2);
        }

        [Test]
        public void should_split_mixed_folder()
        {
            var groups = Group(File("/unsorted/Misc", "Series Title 001.cbz", "Series Title"),
                               File("/unsorted/Misc", "Series Title 002.cbz", "Series Title"),
                               File("/unsorted/Misc", "Other Series 001.cbz", "Other Series"),
                               File("/unsorted/Misc", "Other Series 002.cbz", "Other Series"));

            groups.Should().HaveCount(2);
        }

        [Test]
        public void should_split_off_outlier()
        {
            var groups = Group(File("/unsorted/Series Title", "Series Title 001.cbz", "Series Title"),
                               File("/unsorted/Series Title", "Series Title 002.cbz", "Series Title"),
                               File("/unsorted/Series Title", "Series Title 003.cbz", "Series Title"),
                               File("/unsorted/Series Title", "Series Title 004.cbz", "Series Title"),
                               File("/unsorted/Series Title", "Other Series 001.cbz", "Other Series"));

            groups.Should().BeEquivalentTo(new[]
            {
                new List<string> { "Other Series 001.cbz" },
                new List<string> { "Series Title 001.cbz", "Series Title 002.cbz", "Series Title 003.cbz", "Series Title 004.cbz" }
            });
        }

        [Test]
        public void should_merge_scattered_files_of_one_series()
        {
            var groups = Group(File("/unsorted/a", "Series Title 001.cbz", "Series Title"),
                               File("/unsorted/b", "Series Title 002.cbz", "Series Title"),
                               File("/unsorted", "Series Title 003.cbz"));

            groups.Should().ContainSingle().Which.Should().HaveCount(3);
        }

        [Test]
        public void should_prefer_id_over_title()
        {
            var groups = Group(File("/unsorted", "Series Title 001.cbz", "Series Title", "123"),
                               File("/unsorted", "Series Title Deluxe 001.cbz", "Series Title Deluxe Edition", "123"),
                               File("/unsorted", "Series Title 1 (2012).cbz", "Series Title", "456"));

            groups.Should().BeEquivalentTo(new[]
            {
                new List<string> { "Series Title 001.cbz", "Series Title Deluxe 001.cbz" },
                new List<string> { "Series Title 1 (2012).cbz" }
            });
        }

        [Test]
        public void should_join_untagged_title_to_single_id_group()
        {
            var groups = Group(File("/unsorted", "Series Title 001.cbz", "Series Title", "123"),
                               File("/unsorted/other", "Series Title 002.cbz"));

            groups.Should().ContainSingle();
        }

        [Test]
        public void should_not_join_title_of_other_run_to_id_group()
        {
            var tagged = File("/unsorted", "Series Title 001.cbz", "Series Title", "123");
            tagged.SeriesStartYear = 2011;

            var groups = Group(tagged,
                               File("/unsorted/other", "Series Title 002.cbz"),
                               File("/unsorted/reboot", "Series Title (2016) 001.cbz"));

            groups.Should().BeEquivalentTo(new[]
            {
                new List<string> { "Series Title 001.cbz", "Series Title 002.cbz" },
                new List<string> { "Series Title (2016) 001.cbz" }
            });
        }

        [Test]
        public void should_prefer_tag_series_over_folder_name()
        {
            var groups = Subject.GroupFiles(new List<LocalWorkEvidence>
            {
                File("/unsorted/New Stuff", "001.cbz", "Series Title"),
                File("/unsorted/New Stuff", "002.cbz", "Series Title")
            });

            groups.Should().ContainSingle().Which.Key.Should().Be(WorkGroupingService.SeriesKey(groups[0].Files[0]));
            groups[0].Key.Should().Contain("seriestitle");
        }

        [Test]
        public void should_keep_numberless_titled_file_on_its_own()
        {
            var groups = Group(File("/unsorted/Odd", "Series-Title by Leopard Thyme - The Complete Collection (2021) (Digital) (danke-Empire).cbz"),
                               File("/unsorted/Odd", "Series Title Noir - The Complete Collection (2017) (Digital) (danke-Empire).cbz"),
                               File("/unsorted/Odd", "Series Title Noir - Volume Title (2010) (Digital).cbz"));

            groups.Should().HaveCount(3);
        }
    }
}
