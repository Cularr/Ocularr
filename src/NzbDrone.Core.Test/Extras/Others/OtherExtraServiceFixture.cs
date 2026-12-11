using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Extras.Others;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.Extras.Others
{
    [TestFixture]
    public class OtherExtraServiceFixture : CoreTest<OtherExtraService>
    {
        private Series _series;
        private WorkFile _workFile;
        private LocalWork _localWork;

        private string _seriesFolder;
        private string _chapterFolder;

        [SetUp]
        public void Setup()
        {
            _seriesFolder = @"C:\Test\Series\Series Title".AsOsAgnostic();
            _chapterFolder = @"C:\Test\Unsorted Comic\Series.Title.V01".AsOsAgnostic();

            _series = Builder<Series>.CreateNew()
                                     .With(s => s.Path = _seriesFolder)
                                     .Build();

            var chapters = Builder<Work>.CreateListOfSize(1)
                                        .All()
                                        .With(e => e.VolumeNumber = 1)
                                        .Build()
                                        .ToList();

            _workFile = Builder<WorkFile>.CreateNew()
                                         .With(f => f.Path = Path.Combine(_series.Path, "Volume 1", "Series Title - V01C01.cbr").AsOsAgnostic())
                                         .With(f => f.RelativePath = @"Volume 1\Series Title - V01C01.cbr")
                                         .Build();

            _localWork = Builder<LocalWork>.CreateNew()
                                           .With(l => l.Series = _series)
                                           .With(l => l.Works = chapters)
                                           .With(l => l.Path = Path.Combine(_chapterFolder, "Series.Title.V01C01.cbr").AsOsAgnostic())
                                           .With(l => l.FileChapterInfo = new ParsedWorkInfo
                                           {
                                               VolumeNumbers = [1],
                                               ChapterNumbers = [1]
                                           })
                                           .Build();
        }

        [Test]
        [TestCase("Series Title - V01C01.nfo", "Series Title - V01C01.nfo")]
        [TestCase("Series.Title.Vol01Chap01.nfo", "Series Title - V01C01.nfo")]
        [TestCase("Series-Title-Vol.01Ch.01.nfo", "Series Title - V01C01.nfo")]
        [TestCase("Series Title Volume01Ch01.nfo", "Series Title - V01C01.nfo")]
        [TestCase("Series_Title_V01Chapter01.nfo", "Series Title - V01C01.nfo")]
        [TestCase("V01C01.thumb.jpg", "Series Title - V01C01.jpg")]
        [TestCase(@"Series.Title.V01Ch.01\thumb.jpg", "Series Title - V01C01.jpg")]
        public void should_import_matching_file(string filePath, string expectedOutputPath)
        {
            var files = new List<string> { Path.Combine(_chapterFolder, filePath).AsOsAgnostic() };

            var results = Subject.ImportFiles(_localWork, _workFile, files, true).ToList();

            results.Count.Should().Be(1);

            results[0].RelativePath.AsOsAgnostic().PathEquals(Path.Combine("Volume 1", expectedOutputPath).AsOsAgnostic()).Should().Be(true);
        }

        [Test]
        public void should_not_import_multiple_nfo_files()
        {
            var files = new List<string>
            {
                Path.Combine(_chapterFolder, "Series.Title.V01C01.nfo").AsOsAgnostic(),
                Path.Combine(_chapterFolder, "Series_Title_V01C01.nfo").AsOsAgnostic(),
            };

            var results = Subject.ImportFiles(_localWork, _workFile, files, true).ToList();

            results.Count.Should().Be(1);
        }

        [Test]
        [TestCase(@"audio_folder_1\Series Title V01C01.mka", @"audio_folder_2\Series Title V01C01.mka", "Series Title - V01C01.1.mka", "Series Title - V01C01.2.mka")]
        public void should_import_all_files_with_same_name(string firstExtraFilePath, string secondExtraFilePath, string firstOutputPath, string secondOutputPath)
        {
            var files = new List<string>
            {
                Path.Combine(_chapterFolder, firstExtraFilePath).AsOsAgnostic(),
                Path.Combine(_chapterFolder, secondExtraFilePath).AsOsAgnostic()
            };

            var results = Subject.ImportFiles(_localWork, _workFile, files, true).ToList();

            results.Count.Should().Be(2);

            results[0].RelativePath.AsOsAgnostic().PathEquals(Path.Combine("Volume 1", firstOutputPath).AsOsAgnostic()).Should().Be(true);
            results[1].RelativePath.AsOsAgnostic().PathEquals(Path.Combine("Volume 1", secondOutputPath).AsOsAgnostic()).Should().Be(true);
        }

        [Test]
        public void should_increment_suffix_for_each_duplicate_file()
        {
            var files = new List<string>
            {
                Path.Combine(_chapterFolder, @"audio_folder_1\Series Title V01C01.mka").AsOsAgnostic(),
                Path.Combine(_chapterFolder, @"audio_folder_2\Series Title V01C01.mka").AsOsAgnostic(),
                Path.Combine(_chapterFolder, @"audio_folder_3\Series Title V01C01.mka").AsOsAgnostic(),
            };

            var results = Subject.ImportFiles(_localWork, _workFile, files, true).ToList();

            results.Count.Should().Be(3);
            results[0].RelativePath.AsOsAgnostic().PathEquals(Path.Combine("Volume 1", "Series Title - V01C01.1.mka").AsOsAgnostic()).Should().Be(true);
            results[1].RelativePath.AsOsAgnostic().PathEquals(Path.Combine("Volume 1", "Series Title - V01C01.2.mka").AsOsAgnostic()).Should().Be(true);
            results[2].RelativePath.AsOsAgnostic().PathEquals(Path.Combine("Volume 1", "Series Title - V01C01.3.mka").AsOsAgnostic()).Should().Be(true);
        }

        [Test]
        public void should_suffix_files_matched_by_filename_prefix()
        {
            var files = new List<string>
            {
                Path.Combine(_chapterFolder, "Series.Title.V01C01.behind_scenes.mka").AsOsAgnostic(),
                Path.Combine(_chapterFolder, "Series.Title.V01C01.commentary.mka").AsOsAgnostic(),
            };

            var results = Subject.ImportFiles(_localWork, _workFile, files, true).ToList();

            results.Count.Should().Be(2);
            results[0].RelativePath.AsOsAgnostic().PathEquals(Path.Combine("Volume 1", "Series Title - V01C01.1.mka").AsOsAgnostic()).Should().Be(true);
            results[1].RelativePath.AsOsAgnostic().PathEquals(Path.Combine("Volume 1", "Series Title - V01C01.2.mka").AsOsAgnostic()).Should().Be(true);
        }

        [Test]
        public void should_suffix_files_matched_by_both_filename_and_chapter_info()
        {
            var files = new List<string>
            {
                Path.Combine(_chapterFolder, "Series.Title.V01C01.behind_scenes.mka").AsOsAgnostic(),
                Path.Combine(_chapterFolder, @"extras\V01C01.mka").AsOsAgnostic(),
            };

            var results = Subject.ImportFiles(_localWork, _workFile, files, true).ToList();

            results.Count.Should().Be(2);
            results[0].RelativePath.AsOsAgnostic().PathEquals(Path.Combine("Volume 1", "Series Title - V01C01.1.mka").AsOsAgnostic()).Should().Be(true);
            results[1].RelativePath.AsOsAgnostic().PathEquals(Path.Combine("Volume 1", "Series Title - V01C01.2.mka").AsOsAgnostic()).Should().Be(true);
        }

        [Test]
        public void should_not_suffix_when_other_files_do_not_match_chapter()
        {
            var files = new List<string>
            {
                Path.Combine(_chapterFolder, "Series.Title.V01C01.mka").AsOsAgnostic(),
                Path.Combine(_chapterFolder, "Series.Title.V01C02.mka").AsOsAgnostic(),
            };

            var results = Subject.ImportFiles(_localWork, _workFile, files, true).ToList();

            results.Count.Should().Be(1);
            results[0].RelativePath.AsOsAgnostic().PathEquals(Path.Combine("Volume 1", "Series Title - V01C01.mka").AsOsAgnostic()).Should().Be(true);
        }

        [Test]
        public void should_not_import_file_of_other_chapter_part()
        {
            _localWork.FileChapterInfo.IsChapterPart = true;
            _localWork.FileChapterInfo.ChapterPart = 1;

            var files = new List<string>
            {
                Path.Combine(_chapterFolder, "Series Title v01 - Chapter 1 Part 2.nfo").AsOsAgnostic(),
            };

            Subject.ImportFiles(_localWork, _workFile, files, true).Should().BeEmpty();
        }
    }
}
