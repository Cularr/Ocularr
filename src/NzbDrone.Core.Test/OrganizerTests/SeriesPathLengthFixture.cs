using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.OrganizerTests
{
    [TestFixture]
    public class SeriesPathLengthFixture : CoreTest<FileNameBuilder>
    {
        private const string LongTitle = "As a Watchmaker, I Was Kicked Out of the Craftsman's Guild Because My Incompetence Was Deemed Unnecessary, But I Awakened to My True Power in the Depths of the Dungeon";

        private NamingConfig _namingConfig;

        private int FolderLimit => Math.Min(150, LongPathSupport.MaxFileNameLength);

        [SetUp]
        public void Setup()
        {
            _namingConfig = NamingConfig.Default;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksBySeries(It.IsAny<int>()))
                  .Returns(new List<Work>());
        }

        [Test]
        public void should_keep_short_series_folder()
        {
            Subject.GetSeriesFolder(new Series { Title = "One Piece" }).Should().Be("One Piece");
        }

        [Test]
        public void should_keep_series_folder_within_folder_limit()
        {
            var folder = Subject.GetSeriesFolder(new Series { Title = LongTitle });

            folder.GetByteCount().Should().BeLessOrEqualTo(FolderLimit);

            if (LongTitle.GetByteCount() > FolderLimit)
            {
                folder.Should().StartWith("As a Watchmaker, I Was Kicked Out").And.EndWith("…");
            }
            else
            {
                folder.Should().Be(LongTitle);
            }
        }

        [Test]
        public void should_truncate_series_folder_over_name_limit_with_ellipsis()
        {
            var title = string.Join(" ", Enumerable.Repeat("Watchmaker", 40));

            var folder = Subject.GetSeriesFolder(new Series { Title = title });

            folder.GetByteCount().Should().BeLessOrEqualTo(FolderLimit);
            folder.Should().StartWith("Watchmaker Watchmaker").And.EndWith("…");
        }

        [Test]
        public void should_keep_tokens_after_shortened_series_title_in_folder()
        {
            _namingConfig.SeriesFolderFormat = "{Series Title} [{Series GutterId}]";

            var title = string.Join(" ", Enumerable.Repeat("Watchmaker", 40));
            var first = new Series { Title = title + " One", ForeignSeriesId = System.Guid.NewGuid() };
            var second = new Series { Title = title + " Two", ForeignSeriesId = System.Guid.NewGuid() };

            var firstFolder = Subject.GetSeriesFolder(first);
            var secondFolder = Subject.GetSeriesFolder(second);

            firstFolder.GetByteCount().Should().BeLessOrEqualTo(FolderLimit);
            firstFolder.Should().StartWith("Watchmaker Watchmaker").And.EndWith($"[{first.ForeignSeriesId}]");
            secondFolder.Should().EndWith($"[{second.ForeignSeriesId}]");
            firstFolder.Should().NotBe(secondFolder);
        }

        [Test]
        public void should_count_bytes_for_multibyte_series_folder()
        {
            var title = string.Concat(Enumerable.Repeat("無能は不要と言われ時計使いの僕は", 10));

            var folder = Subject.GetSeriesFolder(new Series { Title = title });

            folder.GetByteCount().Should().BeLessOrEqualTo(FolderLimit);
            folder.Should().StartWith("無能は不要と言われ").And.EndWith("…");
        }

        [Test]
        public void should_shorten_repeated_series_title_in_file_name_to_fit_path()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - {Series Title} - Vol{volume:00} Ch{chapter:00} {Quality Full}";

            var path = BuildLongPath();

            path.GetByteCount().Should().BeLessOrEqualTo(LongPathSupport.MaxFilePathLength);
            Path.GetFileName(path).Should().Contain("Vol01 Ch05").And.EndWith(".cbz");
        }

        [Test]
        public void should_shorten_series_title_in_file_name_to_fit_path()
        {
            var path = BuildLongPath();

            path.GetByteCount().Should().BeLessOrEqualTo(LongPathSupport.MaxFilePathLength);
            Path.GetFileName(path).Should().StartWith("As a Watchmaker").And.Contain("...").And.Contain("Vol01 Ch05").And.EndWith(".cbz");
        }

        private string BuildLongPath()
        {
            var root = @"C:\Test".AsOsAgnostic();
            var remaining = LongPathSupport.MaxFilePathLength - root.Length - 80;
            var segments = new List<string> { root };

            while (remaining > 0)
            {
                var length = System.Math.Min(remaining, 200);
                segments.Add(new string('a', length));
                remaining -= length + 1;
            }

            var chapters = Builder<Work>.CreateListOfSize(1)
                .All()
                .With(e => e.NumberLabel = null)
                .With(e => e.Title = "The First Adventure")
                .With(e => e.VolumeNumber = 1)
                .With(e => e.Number = 5)
                .Build().ToList();
            var series = Builder<Series>.CreateNew()
                .With(s => s.Title = LongTitle)
                .With(s => s.Path = Path.Combine(segments.ToArray()))
                .With(s => s.VolumeFolder = false)
                .With(s => s.Ordering = Order.Hierarchical)
                .Build();
            var workFile = new WorkFile { Quality = new QualityModel(Quality.ScanMQ) };

            Mocker.GetMock<IQualityDefinitionService>()
                .Setup(v => v.Get(It.IsAny<Quality>()))
                .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));

            _namingConfig.RenameChapters = true;

            return Subject.BuildFilePath(chapters, series, workFile, ".cbz");
        }
    }
}
