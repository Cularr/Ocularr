using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Extras.Metadata;
using NzbDrone.Core.Extras.Metadata.Consumers.ComicTags;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MetronInfo;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicTagServiceSeriesDataFixture : ComicTagFixtureBase<ComicTagService>
    {
        [Test]
        public void should_write_every_link_as_metron_info_url()
        {
            GivenWritableFile(ComicTagTestFormat.MetronInfo, null);
            Mocker.SetConstant<IMetronInfoMapper>(new MetronInfoMapper());
            GivenComicTagServices();
            _file.Series.Value.Id = 1;

            Mocker.GetMock<ISeriesExternalLinkService>()
                  .Setup(s => s.GetBySeriesId(1))
                  .Returns(new List<ExternalLink>
                  {
                      new() { Name = "AniList", Url = "https://anilist.co/manga/1", RelationshipType = RelationshipType.Source },
                      new() { Name = "MangaBaka", Url = "https://mangabaka.org/2", RelationshipType = RelationshipType.Source }
                  });

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveWriter>()
                  .Verify(s => s.WriteMetadata(_file.Path, null, It.Is<MetronInfoModel>(m => m.Urls.Count == 2 && m.Urls[0].Url == "https://anilist.co/manga/1" && m.Urls[0].IsPrimary && m.Urls[1].Url == "https://mangabaka.org/2" && !m.Urls[1].IsPrimary)), Times.Once());
        }

        [Test]
        public void should_replace_metron_info_urls_with_series_links()
        {
            GivenWritableFile(ComicTagTestFormat.MetronInfo, new MetronInfoModel { Number = "1", Urls = new List<MetronInfoUrl> { new() { Url = "https://old.example/1", IsPrimary = true } } });
            Mocker.SetConstant<IMetronInfoMapper>(new MetronInfoMapper());
            GivenComicTagServices();
            _file.Series.Value.Id = 1;

            Mocker.GetMock<ISeriesExternalLinkService>()
                  .Setup(s => s.GetBySeriesId(1))
                  .Returns(new List<ExternalLink> { new() { Name = "AniList", Url = "https://anilist.co/manga/1", RelationshipType = RelationshipType.Source } });

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveWriter>()
                  .Verify(s => s.WriteMetadata(_file.Path, null, It.Is<MetronInfoModel>(m => m.Urls.Count == 1 && m.Urls[0].Url == "https://anilist.co/manga/1")), Times.Once());
        }

        [TestCase(ComicTagsTarget.Generic, "https://a.example/1 https://b.example/2")]
        [TestCase(ComicTagsTarget.Komga, "https://a.example/1 https://b.example/2")]
        [TestCase(ComicTagsTarget.Kavita, "https://a.example/1,https://b.example/2")]
        public void should_join_links_for_target(ComicTagsTarget target, string web)
        {
            GivenWritableFile(ComicTagTestFormat.ComicInfo, null);
            ((ComicTagsMetadataSettings)Mocker.Resolve<IMetadataFactory>().Enabled()[0].Definition.Settings).Target = (int)target;
            _file.Series.Value.Id = 1;

            Mocker.GetMock<ISeriesExternalLinkService>()
                  .Setup(s => s.GetBySeriesId(1))
                  .Returns(new List<ExternalLink>
                  {
                      new() { Url = "https://a.example/1", RelationshipType = RelationshipType.Source },
                      new() { Url = "https://b.example/2", RelationshipType = RelationshipType.Source }
                  });

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveWriter>().Verify(s => s.WriteMetadata(_file.Path, It.Is<ComicInfoModel>(c => c.Web == web), null), Times.Once());
        }

        [Test]
        public void should_rewrite_comic_info_when_only_link_separator_changed()
        {
            _file.Series.Value.Id = 1;

            Mocker.GetMock<ISeriesExternalLinkService>()
                  .Setup(s => s.GetBySeriesId(1))
                  .Returns(new List<ExternalLink>
                  {
                      new() { Url = "https://a.example/1", RelationshipType = RelationshipType.Source },
                      new() { Url = "https://b.example/2", RelationshipType = RelationshipType.Source }
                  });

            GivenWritableFile(ComicTagTestFormat.ComicInfo, null);
            ((ComicTagsMetadataSettings)Mocker.Resolve<IMetadataFactory>().Enabled()[0].Definition.Settings).Target = (int)ComicTagsTarget.Kavita;

            Subject.WriteTags(_file, false).Should().Be(ComicTagWriteResult.Written);

            Mocker.GetMock<IComicArchiveWriter>().Verify(s => s.WriteMetadata(_file.Path, It.Is<ComicInfoModel>(c => c.Web == "https://a.example/1,https://b.example/2"), null), Times.Once());
        }

        [Test]
        public void should_write_metron_info_series_summary_as_plain_text()
        {
            GivenWritableFile(ComicTagTestFormat.MetronInfo, null);
            Mocker.SetConstant<IMetronInfoMapper>(new MetronInfoMapper());
            GivenComicTagServices();
            _file.Series.Value.Overview = "**Tobble** is a mercenary.";

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveWriter>()
                  .Verify(s => s.WriteMetadata(_file.Path, null, It.Is<MetronInfoModel>(m => m.Series.Summary == "Tobble is a mercenary." && m.Summary == "Tobble is a mercenary.")), Times.Once());
        }

        [Test]
        public void should_write_isbn_to_comic_info_and_metron_info()
        {
            GivenWritableFile(ComicTagTestFormat.Both, null);
            Mocker.SetConstant<IMetronInfoMapper>(new MetronInfoMapper());
            GivenComicTagServices();
            _file.Works.Value[0].Isbn = "9784088725093";

            Subject.WriteTags(_file, false);

            Mocker.GetMock<IComicArchiveWriter>()
                  .Verify(s => s.WriteMetadata(_file.Path, It.Is<ComicInfoModel>(c => c.GTIN == "9784088725093"), It.Is<MetronInfoModel>(m => m.ISBN == "9784088725093")), Times.Once());
        }
    }
}
