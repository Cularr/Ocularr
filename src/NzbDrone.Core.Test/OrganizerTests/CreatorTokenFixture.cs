using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.OrganizerTests
{
    [TestFixture]
    public class CreatorTokenFixture : CoreTest<FileNameBuilder>
    {
        private Series _series;
        private Work _chapter;
        private WorkFile _workFile;
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>
                .CreateNew()
                .With(s => s.Title = "Series Title")
                .With(s => s.Creators = [
                    new Creator
                    {
                        Name = "Crystal Pretzel",
                        OriginalName = "鈴木栄二郎",
                        Roles = [CreatorRole.StoryAndArt]
                    }
                ])
                .Build();

            _namingConfig = NamingConfig.Default;
            _namingConfig.RenameChapters = true;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksBySeries(It.IsAny<int>()))
                  .Returns(new List<Work>());

            _chapter = Builder<Work>.CreateNew()
                .With(e => e.NumberLabel = null)
                .With(e => e.Title = "Chapter Title")
                .With(e => e.VolumeNumber = 1)
                .With(e => e.Number = 1)
                .With(e => e.AbsoluteNumber = 1)
                .Build();

            _workFile = new WorkFile { Quality = new QualityModel(Quality.ScanMQ), ReleaseGroup = "OcularrTest" };

            Mocker.GetMock<IQualityDefinitionService>()
                .Setup(v => v.Get(Moq.It.IsAny<Quality>()))
                .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));

            Mocker.GetMock<ICustomFormatService>()
                  .Setup(v => v.All())
                  .Returns(new List<CustomFormat>());
        }

        private string BuildFileName(string format)
        {
            _namingConfig.HierarchicalChapterFormat = format;

            return Subject.BuildFileName([_chapter], _series, _workFile);
        }

        [Test]
        public void should_format_creator_story_token()
        {
            _series.Creators =
            [
                new Creator { Name = "Candy Mule", Roles = [CreatorRole.Story] }
            ];

            BuildFileName("{Creator Story}").Should().Be("Candy Mule");
        }

        [Test]
        public void should_format_creator_art_token()
        {
            _series.Creators =
            [
                new Creator { Name = "Cactus Lodge", Roles = [CreatorRole.Art] }
            ];

            BuildFileName("{Creator Art}").Should().Be("Cactus Lodge");
        }

        [Test]
        public void should_format_creator_story_and_art_token()
        {
            BuildFileName("{Creator StoryAndArt}").Should().Be("Crystal Pretzel");
        }

        [Test]
        public void should_format_creator_translator_token()
        {
            _series.Creators =
            [
                new Creator { Name = "John Smith", Roles = [CreatorRole.Translator] }
            ];

            BuildFileName("{Creator Translator}").Should().Be("John Smith");
        }

        [Test]
        public void should_format_creator_editor_token()
        {
            _series.Creators =
            [
                new Creator { Name = "Jane Editor", Roles = [CreatorRole.Editor] }
            ];

            BuildFileName("{Creator Editor}").Should().Be("Jane Editor");
        }

        [Test]
        public void should_format_creator_lettering_token()
        {
            _series.Creators =
            [
                new Creator { Name = "Mark Letters", Roles = [CreatorRole.Lettering] }
            ];

            BuildFileName("{Creator Lettering}").Should().Be("Mark Letters");
        }

        [Test]
        public void should_format_creator_colorist_token()
        {
            _series.Creators =
            [
                new Creator { Name = "Lisa Colors", Roles = [CreatorRole.Colorist] }
            ];

            BuildFileName("{Creator Colorist}").Should().Be("Lisa Colors");
        }

        [Test]
        public void should_format_creator_cover_artist_token()
        {
            _series.Creators =
            [
                new Creator { Name = "Cover Artist", Roles = [CreatorRole.CoverArtist] }
            ];

            BuildFileName("{Creator CoverArtist}").Should().Be("Cover Artist");
        }

        [Test]
        public void should_format_creator_original_creator_token()
        {
            _series.Creators =
            [
                new Creator { Name = "Original Creator", Roles = [CreatorRole.OriginalCreator] }
            ];

            BuildFileName("{Creator OriginalCreator}").Should().Be("Original Creator");
        }

        [Test]
        public void should_format_creator_assistant_token()
        {
            _series.Creators =
            [
                new Creator { Name = "Assistant Person", Roles = [CreatorRole.Assistant] }
            ];

            BuildFileName("{Creator Assistant}").Should().Be("Assistant Person");
        }

        [Test]
        public void should_format_creator_all_token()
        {
            _series.Creators =
            [
                new Creator { Name = "Writer A", Roles = [CreatorRole.Story] },
                new Creator { Name = "Artist B", Roles = [CreatorRole.Art] }
            ];

            BuildFileName("{Creator All}").Should().Be("Writer A, Artist B");
        }

        [Test]
        public void should_format_multiple_creators_for_same_role()
        {
            _series.Creators =
            [
                new Creator { Name = "Writer A", Roles = [CreatorRole.Story] },
                new Creator { Name = "Writer B", Roles = [CreatorRole.Story] }
            ];

            BuildFileName("{Creator Story}").Should().Be("Writer A, Writer B");
        }

        [Test]
        public void should_return_empty_string_when_creators_list_is_null()
        {
            _series.Creators = null;

            BuildFileName("{Creator Story}").Should().BeEmpty();
        }

        [Test]
        public void should_return_empty_string_for_role_with_no_matching_creator()
        {
            _series.Creators =
            [
                new Creator { Name = "Writer A", Roles = [CreatorRole.Story] }
            ];

            BuildFileName("{Creator Art}").Should().BeEmpty();
        }

        [Test]
        public void should_format_creator_original_story_token()
        {
            _series.Creators =
            [
                new Creator { Name = "Candy Mule", OriginalName = "田中さくら", Roles = [CreatorRole.Story] }
            ];

            BuildFileName("{Creator Original Story}").Should().Be("田中さくら");
        }

        [Test]
        public void should_format_creator_original_story_falls_back_to_name_when_original_name_is_null()
        {
            _series.Creators =
            [
                new Creator { Name = "Candy Mule", OriginalName = null, Roles = [CreatorRole.Story] }
            ];

            BuildFileName("{Creator Original Story}").Should().Be("Candy Mule");
        }

        [Test]
        public void should_format_creator_original_art_token()
        {
            _series.Creators =
            [
                new Creator { Name = "Cactus Lodge", OriginalName = "小林誠", Roles = [CreatorRole.Art] }
            ];

            BuildFileName("{Creator Original Art}").Should().Be("小林誠");
        }

        [Test]
        public void should_format_creator_original_story_and_art_token()
        {
            BuildFileName("{Creator Original StoryAndArt}").Should().Be("鈴木栄二郎");
        }

        [Test]
        public void should_format_creator_original_all_token()
        {
            _series.Creators =
            [
                new Creator { Name = "Writer A", OriginalName = "作家A", Roles = [CreatorRole.Story] },
                new Creator { Name = "Artist B", OriginalName = null, Roles = [CreatorRole.Art] }
            ];

            BuildFileName("{Creator Original All}").Should().Be("作家A, Artist B");
        }

        [Test]
        public void should_use_creator_token_in_series_folder_format()
        {
            _namingConfig.SeriesFolderFormat = "{Series Title} ({Creator StoryAndArt})";

            Subject.GetSeriesFolder(_series).Should().Be("Series Title (Crystal Pretzel)");
        }

        [Test]
        public void should_use_creator_token_in_volume_folder_format()
        {
            _namingConfig.VolumeFolderFormat = "Volume {volume:00} ({Creator StoryAndArt})";

            Subject.GetVolumeFolder(_series, 1, _namingConfig).Should().Be("Volume 01 (Crystal Pretzel)");
        }
    }
}
