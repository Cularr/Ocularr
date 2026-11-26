using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicTagMetronMergeFixture : ComicTagFixtureBase<ComicTagService>
    {
        [Test]
        public void should_keep_ids_of_existing_alternative_names_and_stories()
        {
            var existing = new MetronInfoModel
            {
                Number = "1",
                Series = new MetronInfoSeries { Name = "Test Manga", AlternativeNames = new List<MetronInfoAlternativeName> { new() { Id = "123", Name = "テストマンガ", Language = "ja" } } },
                Stories = new List<MetronInfoStory> { new() { Id = "456", Title = "Search for Minerva" } }
            };

            GivenWritableFile(ComicTagTestFormat.MetronInfo, existing);
            Mocker.GetMock<IMetronInfoMapper>()
                  .Setup(s => s.ConvertFromComicInfo(It.IsAny<ComicInfoModel>(), It.IsAny<Series>()))
                  .Returns<ComicInfoModel, Series>((c, s) => new MetronInfoMapper().ConvertFromComicInfo(c, s));
            Mocker.GetMock<ISeriesTranslationService>()
                  .Setup(s => s.GetTranslations(It.IsAny<int>()))
                  .Returns(new List<SeriesTranslation> { new() { Language = Language.Japanese, Title = "テストマンガ" } });
            _file.Works.Value[0].Titles = new List<WorkTitle> { new() { Language = Language.English, Title = "Search for Minerva" } };

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveWriter>()
                  .Verify(v => v.WriteMetadata(_file.Path, It.IsAny<ComicInfoModel>(), It.Is<MetronInfoModel>(m => m.Series.AlternativeNames.Single().Id == "123" && m.Stories.Single().Id == "456")), Times.Once());
        }

        [Test]
        public void should_record_metron_info_changes_in_retag_event()
        {
            var existing = new MetronInfoModel { Number = "1", Series = new MetronInfoSeries { Name = "Test Manga" } };

            GivenWritableFile(ComicTagTestFormat.MetronInfo, existing);
            Mocker.GetMock<IMetronInfoMapper>()
                  .Setup(s => s.ConvertFromComicInfo(It.IsAny<ComicInfoModel>(), It.IsAny<Series>()))
                  .Returns<ComicInfoModel, Series>((c, s) => new MetronInfoMapper().ConvertFromComicInfo(c, s));
            _file.Works.Value[0].Titles = new List<WorkTitle> { new() { Language = Language.English, Title = "Search for Minerva" } };

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.Is<WorkFileRetaggedEvent>(e => e.Diff.ContainsKey("Stories"))), Times.Once());
        }

        [Test]
        public void should_keep_ids_of_stories_sharing_a_title()
        {
            Mocker.SetConstant<IMetronInfoMapper>(new MetronInfoMapper());
            Mocker.SetConstant<IMetronInfoXmlWriter>(new MetronInfoXmlWriter());
            GivenComicTagServices();

            var existing = new MetronInfoModel
            {
                Number = "1",
                Series = new MetronInfoSeries { Name = "Test Manga" },
                Stories = new List<MetronInfoStory> { new() { Id = "1", Title = "Prologue" }, new() { Id = "2", Title = "Prologue" } }
            };
            var tag = new ComicTag { Series = "Test Manga", Number = "1", Stories = new List<string> { "Prologue", "Prologue", "Epilogue" } };

            var result = Mocker.Resolve<IComicTagMerger>().BuildChangedMetronInfo("x.cbz", tag, new ComicTagSeries(_file.Series, _file.Series, new List<string>()), ComicMarkers.ForFile(_file), false, existing, true);

            result.Stories.Select(s => s.Id).Should().Equal("1", "2", null);
        }

        [Test]
        public void should_keep_ids_of_existing_resources()
        {
            var existing = GivenMergeExisting();
            existing.Genres = new List<MetronInfoResource> { new() { Id = "11", Value = "Adventure" } };
            existing.Tags = new List<MetronInfoResource> { new() { Id = "12", Value = "Pirates" } };
            existing.Characters = new List<MetronInfoResource> { new() { Id = "13", Value = "Kite Heron" }, new() { Id = "14", Value = "Moss Lantern" } };
            existing.Teams = new List<MetronInfoResource> { new() { Id = "15", Value = "Pebble Crew" } };
            existing.Locations = new List<MetronInfoResource> { new() { Id = "16", Value = "Willow Harbor" } };
            existing.Arcs = new List<MetronInfoArc> { new() { Id = "17", Name = "Ember Isle" } };
            var tag = new ComicTag
            {
                Series = "Test Manga",
                Number = "1",
                Genre = "Adventure, Comedy",
                Tags = "Pirates",
                Characters = "Kite Heron, Moss Lantern",
                Teams = "Pebble Crew",
                Locations = "Willow Harbor",
                StoryArc = "Ember Isle"
            };

            var result = BuildMerged(tag, existing);

            result.Genres.Select(g => g.Id).Should().Equal("11", null);
            result.Tags.Single().Id.Should().Be("12");
            result.Characters.Select(c => c.Id).Should().Equal("13", "14");
            result.Teams.Single().Id.Should().Be("15");
            result.Locations.Single().Id.Should().Be("16");
            result.Arcs.Single().Id.Should().Be("17");
            new MetronInfoXmlWriter().Write(result).Should().Contain("<Character id=\"13\">Kite Heron</Character>");
        }

        [Test]
        public void should_keep_ids_of_existing_credits_and_imprint()
        {
            var existing = GivenMergeExisting();
            existing.Publisher = new MetronInfoPublisher { Id = "21", Name = "Quillmark Press", Imprint = new MetronInfoResource { Id = "22", Value = "Quillmark Kids" } };
            existing.Credits = new List<MetronInfoCredit>
            {
                new() { Creator = new MetronInfoResource { Id = "23", Value = "Ada Ember" }, Roles = new List<MetronInfoRole> { new() { Id = "1", Name = "Writer" } } },
                new() { Creator = new MetronInfoResource { Id = "24", Value = "Bo Larkspur" }, Roles = new List<MetronInfoRole> { new() { Id = "5", Name = "Penciller" } } }
            };
            var tag = new ComicTag { Series = "Test Manga", Number = "1", Publisher = "Quillmark Press", Imprint = "Quillmark Kids", Writer = "Ada Ember", Penciller = "Cy Pebble" };

            var result = BuildMerged(tag, existing);

            result.Publisher.Imprint.Id.Should().Be("22");
            result.Credits.Select(c => c.Creator.Id).Should().Equal("23", null);
            result.Credits[0].Roles.Single().Id.Should().Be("1");
        }

        private MetronInfoModel GivenMergeExisting()
        {
            Mocker.SetConstant<IMetronInfoMapper>(new MetronInfoMapper());
            Mocker.SetConstant<IMetronInfoXmlWriter>(new MetronInfoXmlWriter());
            GivenComicTagServices();

            return new MetronInfoModel { Number = "1", Series = new MetronInfoSeries { Name = "Test Manga" } };
        }

        private MetronInfoModel BuildMerged(ComicTag tag, MetronInfoModel existing)
        {
            return Mocker.Resolve<IComicTagMerger>().BuildChangedMetronInfo("x.cbz", tag, new ComicTagSeries(_file.Series, _file.Series, new List<string>()), ComicMarkers.ForFile(_file), false, existing, true);
        }
    }
}
