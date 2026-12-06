using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Comic;
using NzbDrone.Core.ImportLists.Exclusions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.MetadataSource
{
    [TestFixture]
    public class RemoteSeriesCandidateServiceFixture : CoreTest<RemoteSeriesCandidateService>
    {
        private Series _primarySeries;
        private Series _other;

        [SetUp]
        public void Setup()
        {
            _primarySeries = new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000001"), Title = "Series Title", Year = 2012 };
            _other = new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000002"), Title = "Other Series", Year = 2015 };

            Mocker.GetMock<ISearchForNewSeries>()
                  .Setup(s => s.SearchForNewSeries(It.IsAny<string>(), It.IsAny<Language>(), It.IsAny<IReadOnlyCollection<string>>()))
                  .Returns(new List<Series>());

            Mocker.SetConstant<ISeriesIdentificationService>(Mocker.Resolve<SeriesIdentificationService>());
        }

        private static LocalWorkEvidence File(string name, string tagSeries = null, string creator = null, string publisher = null)
        {
            var file = new LocalWorkEvidence { Path = "/library/Folder/" + name, FolderTitle = "Folder", SeriesTitle = tagSeries, Publisher = publisher, FileInfo = Parser.Parser.ParsePath(name) };

            if (creator != null)
            {
                file.Creators.Add(creator);
            }

            if (tagSeries != null)
            {
                file.Sources = EvidenceSources.Tags;
            }

            return file;
        }

        private static LocalSeriesGroup Group(params LocalWorkEvidence[] files)
        {
            return new LocalSeriesGroup("/library/Folder", files.ToList());
        }

        private int GutterCalls()
        {
            return Mocker.GetMock<ISearchForNewSeries>().Invocations.Count +
                   Mocker.GetMock<IProvideSeriesInfo>().Invocations.Count +
                   Mocker.GetMock<IExternalLinkResolver>().Invocations.Count;
        }

        [Test]
        public void should_pick_series_resolved_from_ids()
        {
            var file = File("Series Title 001.cbz");
            var link = new ExternalLink { Name = "ComicVine", ExternalId = "49901" };
            file.FolderLinks.Add(link);

            Mocker.GetMock<IExternalLinkResolver>().Setup(s => s.Resolve(link, Language.English)).Returns(_primarySeries);

            var group = Group(file);
            Subject.Identify(group, Language.English, "Folder");

            group.Candidate.Series.Should().BeSameAs(_primarySeries);
            group.Distance.MaxPenalty("series_id").Should().Be(0);
        }

        [Test]
        public void should_prefer_library_series_for_ids()
        {
            var file = File("Series Title 001.cbz");
            var link = new ExternalLink { Name = "ComicVine", ExternalId = "49901" };
            file.Links.Add(link);

            Mocker.GetMock<ISeriesExternalLinkService>().Setup(s => s.FindSeriesByLink(link)).Returns(_primarySeries);

            var group = Group(file);
            Subject.Identify(group, Language.English, "Folder");

            group.Candidate.Series.Should().BeSameAs(_primarySeries);
            GutterCalls().Should().Be(0);
        }

        [Test]
        public void should_resolve_series_from_isbn()
        {
            var file = File("Series Title v01.cbz");
            file.Isbns.Add("9781302928995");

            Mocker.GetMock<ISearchForNewSeries>()
                  .Setup(s => s.SearchForNewSeriesByWorkId("isbn", "9781302928995", Language.English))
                  .Returns(new List<Series> { _primarySeries });

            var group = Group(file);
            Subject.Identify(group, Language.English, "Folder");

            group.Candidate.Series.Should().BeSameAs(_primarySeries);
            group.Candidate.IsbnMatch.Should().BeTrue();
            group.Distance.MaxPenalty("series_id").Should().Be(0);
            Mocker.GetMock<ISearchForNewSeries>().Verify(s => s.SearchForNewSeriesByWorkId("isbn", "9781302928995", Language.English), Times.Once());
        }

        [Test]
        public void should_stop_after_first_resolved_isbn()
        {
            var first = File("Series Title v01.cbz");
            var second = File("Series Title v02.cbz");
            first.Isbns.Add("9781302928995");
            second.Isbns.Add("9781937867522");

            Mocker.GetMock<ISearchForNewSeries>()
                  .Setup(s => s.SearchForNewSeriesByWorkId("isbn", It.IsAny<string>(), Language.English))
                  .Returns(new List<Series> { _primarySeries });

            Subject.Identify(Group(first, second), Language.English, "Folder");

            GutterCalls().Should().Be(1);
        }

        [Test]
        public void should_search_title_when_isbn_is_unknown()
        {
            var file = File("Series Title v01.cbz");
            file.Isbns.Add("9781302928995");

            Mocker.GetMock<ISearchForNewSeries>()
                  .Setup(s => s.SearchForNewSeriesByWorkId("isbn", It.IsAny<string>(), It.IsAny<Language>()))
                  .Returns(new List<Series>());
            Mocker.GetMock<ISearchForNewSeries>()
                  .Setup(s => s.SearchForNewSeries("Series Title", Language.English, It.IsAny<IReadOnlyCollection<string>>()))
                  .Returns(new List<Series> { _primarySeries });

            var group = Group(file);
            Subject.Identify(group, Language.English, "Series Title");

            group.Candidate.Series.Should().BeSameAs(_primarySeries);
            group.Candidate.IsbnMatch.Should().BeFalse();
        }

        [Test]
        public void should_flag_conflicting_ids_as_mixed()
        {
            var first = File("Series Title 001.cbz");
            var second = File("Other Series 001.cbz");
            first.Links.Add(new ExternalLink { Name = "Metron", ExternalId = "1" });
            second.Links.Add(new ExternalLink { Name = "Metron", ExternalId = "2" });

            Mocker.GetMock<IExternalLinkResolver>().Setup(s => s.Resolve(first.Links[0], It.IsAny<Language>())).Returns(_primarySeries);
            Mocker.GetMock<IExternalLinkResolver>().Setup(s => s.Resolve(second.Links[0], It.IsAny<Language>())).Returns(_other);

            var group = Group(first, second);
            Subject.Identify(group, Language.English, "Folder");

            group.Mixed.Should().BeTrue();
            group.Candidate.Should().BeNull();
        }

        [Test]
        public void should_flag_folder_as_mixed_when_no_series_is_shared_by_all_files()
        {
            var third = new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000005"), Title = "Fourth Series", Year = 2015 };
            var a = new ExternalLink { Name = "Metron", ExternalId = "1" };
            var b = new ExternalLink { Name = "Metron", ExternalId = "2" };
            var c = new ExternalLink { Name = "Metron", ExternalId = "3" };
            var files = new[] { File("One 001.cbz"), File("Two 001.cbz"), File("Three 001.cbz") };
            files[0].Links.AddRange(new[] { a, b });
            files[1].Links.AddRange(new[] { b, c });
            files[2].Links.AddRange(new[] { a, c });

            Mocker.GetMock<ISeriesExternalLinkService>().Setup(s => s.FindSeriesByLink(a)).Returns(_primarySeries);
            Mocker.GetMock<ISeriesExternalLinkService>().Setup(s => s.FindSeriesByLink(b)).Returns(_other);
            Mocker.GetMock<ISeriesExternalLinkService>().Setup(s => s.FindSeriesByLink(c)).Returns(third);

            var group = Group(files);
            Subject.Identify(group, Language.English, "Folder");

            group.Mixed.Should().BeTrue();
            group.Candidate.Should().BeNull();
        }

        [Test]
        public void should_decide_between_series_when_links_of_the_same_files_disagree()
        {
            var manga = new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000003"), Title = "Third & Fourth Series", Year = 2007 };
            var edition = new Series { ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000004"), Title = "Third & Fourth Series", Year = 2010 };
            var mangaLink = new ExternalLink { Url = "https://mangabaka.org/manga/1070209/Third-Fourth-Series" };
            var editionLink = new ExternalLink { Url = "https://www.comics.org/series/73816/" };
            var files = new[] { File("Third and Fourth Series Vol. 10.cbz", "Third & Fourth Series"), File("Third and Fourth Series Vol. 12.cbz", "Third & Fourth Series") };

            foreach (var file in files)
            {
                file.SeriesStartYear = 2007;
                file.Links.Add(mangaLink);
                file.Links.Add(editionLink);
            }

            Mocker.GetMock<IExternalLinkResolver>().Setup(s => s.Resolve(mangaLink, It.IsAny<Language>())).Returns(manga);
            Mocker.GetMock<IExternalLinkResolver>().Setup(s => s.Resolve(editionLink, It.IsAny<Language>())).Returns(edition);

            var group = Group(files);
            Subject.Identify(group, Language.English, "Third & Fourth Series");

            group.Mixed.Should().BeFalse();
            group.Candidate.Series.Should().BeSameAs(manga);
        }

        [Test]
        public void should_not_pick_novel_from_ids()
        {
            var file = File("Series Title 001.cbz");
            file.Links.Add(new ExternalLink { Name = "Metron", ExternalId = "1" });
            _primarySeries.SeriesType = SeriesType.Novel;

            Mocker.GetMock<IExternalLinkResolver>().Setup(s => s.Resolve(file.Links[0], It.IsAny<Language>())).Returns(_primarySeries);

            var group = Group(file);
            Subject.Identify(group, Language.English, "Folder");

            group.Candidate.Should().BeNull();
        }

        [Test]
        public void should_search_tag_majority_with_creator_and_publisher()
        {
            Mocker.GetMock<ISearchForNewSeries>()
                  .Setup(s => s.SearchForNewSeries("Series Title creator:\"Moon K. Avenue\" publisher:\"Carpet\"", Language.English, It.IsAny<IReadOnlyCollection<string>>()))
                  .Returns(new List<Series> { _primarySeries });

            var group = Group(File("001.cbz", "Series Title", "Moon K. Avenue", "Carpet"),
                              File("002.cbz", "Series Title", "Moon K. Avenue", "Carpet"),
                              File("003.cbz", "Series Title Special", null, null));
            Subject.Identify(group, Language.English, "Folder");

            group.Candidate.Series.Should().BeSameAs(_primarySeries);
            Mocker.GetMock<ISearchForNewSeries>().Verify(s => s.SearchForNewSeries("Folder", It.IsAny<Language>(), It.IsAny<IReadOnlyCollection<string>>()), Times.Never());
        }

        [Test]
        public void should_drop_markers_when_search_returns_nothing()
        {
            Mocker.GetMock<ISearchForNewSeries>()
                  .Setup(s => s.SearchForNewSeries("Series Title", Language.English, It.IsAny<IReadOnlyCollection<string>>()))
                  .Returns(new List<Series> { _primarySeries });

            var group = Group(File("001.cbz", "Series Title", "Moon K. Avenue", "Carpet"), File("002.cbz", "Series Title", "Moon K. Avenue", "Carpet"));
            Subject.Identify(group, Language.English, "Folder");

            group.Candidate.Series.Should().BeSameAs(_primarySeries);
            GutterCalls().Should().Be(3);
        }

        [Test]
        public void should_flag_folder_without_tag_majority_as_mixed()
        {
            var group = Group(File("001.cbz", "Series Title"), File("002.cbz", "Other Series"), File("003.cbz", "Fourth Series"));
            Subject.Identify(group, Language.English, "Folder");

            group.Mixed.Should().BeTrue();
            GutterCalls().Should().Be(0);
        }

        [Test]
        public void should_search_file_title_majority_before_folder_name()
        {
            Mocker.GetMock<ISearchForNewSeries>()
                  .Setup(s => s.SearchForNewSeries("Series Title", Language.English, It.IsAny<IReadOnlyCollection<string>>()))
                  .Returns(new List<Series> { _primarySeries });
            Mocker.GetMock<ISearchForNewSeries>()
                  .Setup(s => s.SearchForNewSeries("Comics To Sort", Language.English, It.IsAny<IReadOnlyCollection<string>>()))
                  .Returns(new List<Series> { _other });

            var group = Group(File("Series Title 001.cbz"), File("Series Title 002.cbz"));
            Subject.Identify(group, Language.English, "Comics To Sort");

            group.Candidate.Series.Should().BeSameAs(_primarySeries);
            Mocker.GetMock<ISearchForNewSeries>().Verify(s => s.SearchForNewSeries("Comics To Sort", Language.English, It.IsAny<IReadOnlyCollection<string>>()), Times.Never());
        }

        [Test]
        public void should_load_works_of_best_candidate_for_page_counts()
        {
            var file = File("Series Title 001.cbz");
            file.PageCount = 44;

            Mocker.GetMock<ISearchForNewSeries>()
                  .Setup(s => s.SearchForNewSeries("Series Title", Language.English, It.IsAny<IReadOnlyCollection<string>>()))
                  .Returns(new List<Series> { _primarySeries });
            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(_primarySeries.ForeignSeriesId, Language.English))
                  .Returns(new SeriesInfo { Series = _primarySeries, Works = new List<Work> { new Work { Number = 1, PageCount = 44 } } });
            Mocker.GetMock<ISeriesCandidateService>()
                  .Setup(s => s.MapWorks(It.IsAny<CandidateSeries>(), It.IsAny<IEnumerable<LocalWorkEvidence>>(), It.IsAny<SeriesWorks>()))
                  .Callback<CandidateSeries, IEnumerable<LocalWorkEvidence>, SeriesWorks>((c, f, w) => c.MappedWorks = f.ToDictionary(e => e.Path, _ => w.Works));

            var group = Group(file);
            Subject.Identify(group, Language.English, "Series Title");

            group.Decision.Should().Be(IdentificationDecision.Automatic);
            GutterCalls().Should().BeLessOrEqualTo(3);
        }

        [Test]
        public void should_keep_search_result_when_work_lookup_fails()
        {
            var file = File("Series Title 001.cbz");
            file.PageCount = 44;

            Mocker.GetMock<ISearchForNewSeries>().Setup(s => s.SearchForNewSeries("Series Title", Language.English, It.IsAny<IReadOnlyCollection<string>>())).Returns(new List<Series> { _primarySeries });
            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(_primarySeries.ForeignSeriesId, Language.English))
                  .Throws(new HttpException(new HttpRequest("https://gutter.test"), new HttpResponse(new HttpRequest("https://gutter.test"), new HttpHeader(), "", HttpStatusCode.ServiceUnavailable)));

            var group = Group(file);
            Subject.Identify(group, Language.English, "Series Title");

            group.Candidate.Series.Should().BeSameAs(_primarySeries);
        }

        [Test]
        public void should_map_remote_works_with_distinct_ids_and_relationships()
        {
            var file = File("Series Title v01-02.cbz");
            file.PageCount = 300;
            var volumes = Enumerable.Range(1, 2).Select(i => new Work { ForeignWorkId = new Guid($"00000000-0000-0000-0000-00000000010{i}"), VolumeNumber = i }).ToList();
            var chapter = new Work { ForeignWorkId = new Guid("00000000-0000-0000-0000-000000000201"), Number = 1 };
            var collection = new WorkCollection { Language = "en" };
            SeriesWorks mapped = null;

            Mocker.GetMock<ISearchForNewSeries>().Setup(s => s.SearchForNewSeries("Series Title", Language.English, It.IsAny<IReadOnlyCollection<string>>())).Returns(new List<Series> { _primarySeries });
            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(_primarySeries.ForeignSeriesId, Language.English))
                  .Returns(new SeriesInfo
                  {
                      Series = _primarySeries,
                      Works = volumes.Append(chapter).ToList(),
                      Collections = new List<ForeignWorkCollection> { new ForeignWorkCollection(collection, volumes.Select(v => v.ForeignWorkId).ToList()) },
                      Bindings = new List<ForeignWorkBinding> { new ForeignWorkBinding(volumes[0].ForeignWorkId, chapter.ForeignWorkId) }
                  });
            Mocker.GetMock<ISeriesCandidateService>()
                  .Setup(s => s.MapWorks(It.IsAny<CandidateSeries>(), It.IsAny<IEnumerable<LocalWorkEvidence>>(), It.IsAny<SeriesWorks>()))
                  .Callback<CandidateSeries, IEnumerable<LocalWorkEvidence>, SeriesWorks>((_, _, w) => mapped = w);

            Subject.Identify(Group(file), Language.English, "Series Title");

            mapped.Works.Select(w => w.Id).Should().OnlyHaveUniqueItems().And.NotContain(0);
            mapped.Collections.Should().ContainSingle().Which.Id.Should().NotBe(0);
            mapped.Members.Select(m => m.WorkId).Should().Equal(volumes.Select(v => v.Id));
            mapped.Members.Should().OnlyContain(m => m.CollectionId == collection.Id);
            mapped.Bindings.Should().ContainSingle(b => b.ParentWorkId == volumes[0].Id && b.ChildWorkId == chapter.Id);
        }

        [Test]
        public void should_search_single_tagged_sample()
        {
            var group = Group(File("001.cbz", "Series Title"), File("002.cbz"), File("003.cbz"));
            Subject.Identify(group, Language.English, "Folder");

            Mocker.GetMock<ISearchForNewSeries>().Verify(s => s.SearchForNewSeries("Series Title", Language.English, It.IsAny<IReadOnlyCollection<string>>()), Times.Once());
        }

        [Test]
        public void should_pick_series_from_folder_ids_without_samples()
        {
            var link = new ExternalLink { Name = "ComicVine", ExternalId = "49901" };
            var group = Group();
            group.FolderLinks.Add(link);

            Mocker.GetMock<IExternalLinkResolver>().Setup(s => s.Resolve(link, Language.English)).Returns(_primarySeries);

            Subject.Identify(group, Language.English, "Folder");

            group.Candidate.Series.Should().BeSameAs(_primarySeries);
        }

        [Test]
        public void should_make_at_most_three_gutter_calls()
        {
            var files = Enumerable.Range(1, 5).Select(i =>
            {
                var file = File($"Series Title {i:D3}.cbz");
                file.Links.Add(new ExternalLink { Name = "Metron", ExternalId = i.ToString() });
                return file;
            }).ToArray();

            var group = Group(files);
            Subject.Identify(group, Language.English, "Series Title");

            GutterCalls().Should().BeLessOrEqualTo(3);
        }

        [Test]
        public void should_never_be_automatic_for_excluded_series()
        {
            Mocker.GetMock<ISearchForNewSeries>()
                  .Setup(s => s.SearchForNewSeries(It.IsAny<string>(), Language.English, It.IsAny<IReadOnlyCollection<string>>()))
                  .Returns(new List<Series> { _primarySeries });
            Mocker.GetMock<IImportListExclusionService>()
                  .Setup(s => s.FindByForeignSeriesId(_primarySeries.ForeignSeriesId))
                  .Returns(new ImportListExclusion());

            var group = Group(File("001.cbz", "Series Title", "Moon K. Avenue"), File("002.cbz", "Series Title", "Moon K. Avenue"));
            _primarySeries.Creators = new List<Creator> { new Creator { Name = "Moon K. Avenue" } };
            Subject.Identify(group, Language.English, "Folder");

            group.Candidate.Excluded.Should().BeTrue();
            group.Decision.Should().NotBe(IdentificationDecision.Automatic);
        }

        [Test]
        public void should_treat_gutter_failure_as_no_result()
        {
            Mocker.GetMock<ISearchForNewSeries>()
                  .Setup(s => s.SearchForNewSeries(It.IsAny<string>(), It.IsAny<Language>(), It.IsAny<IReadOnlyCollection<string>>()))
                  .Throws(new NzbDrone.Core.MetadataSource.Gutter.GutterException("down"));

            var group = Group(File("Series Title 001.cbz"));
            Subject.Identify(group, Language.English, "Series Title");

            group.Decision.Should().Be(IdentificationDecision.Unknown);
        }
    }
}
