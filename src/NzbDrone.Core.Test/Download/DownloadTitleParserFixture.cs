using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.History;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.Download
{
    [TestFixture]
    public class DownloadTitleParserFixture : CoreTest<DownloadTitleParser>
    {
        private DownloadClientItem _item;

        [SetUp]
        public void Setup()
        {
            _item = new DownloadClientItem { DownloadId = "download", Title = "Series Title v01 (Digital) (Group Name)" };

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.Find("download", WorkHistoryEventType.Grabbed))
                  .Returns(new List<WorkHistory> { new WorkHistory { WorkId = 5, Languages = new List<Language> { Language.Unknown, Language.English } } });
        }

        [Test]
        public void should_use_grabbed_language_as_fallback()
        {
            var info = Subject.ParseTitle(_item);

            info.FallbackLanguage.Should().Be(Language.English);
            info.Languages.Should().NotContain(Language.English);
        }

        [Test]
        public void should_return_grabbed_works()
        {
            Subject.GetGrabbedWorkIds(_item).Should().BeEquivalentTo(new[] { 5 });
        }

        [Test]
        public void should_prefer_grabbed_edition_of_volume()
        {
            var seriesWorks = GivenEditions(out var japanese, out var english, out _);

            Subject.PreferGrabbedWorks(_item, new Series(), seriesWorks, new List<Work> { japanese }).Should().Equal(english);
        }

        [Test]
        public void should_drop_chapters_covered_by_grabbed_volume()
        {
            var seriesWorks = GivenEditions(out var japanese, out var english, out var chapter);

            Subject.PreferGrabbedWorks(_item, new Series(), seriesWorks, new List<Work> { japanese, chapter }).Should().Equal(english);
        }

        [Test]
        public void should_prefer_grabbed_edition_of_remote_work()
        {
            var seriesWorks = GivenEditions(out var japanese, out var english, out _);
            var remoteWork = new RemoteWork { Series = new Series { Id = 7 }, Works = new List<Work> { japanese } };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(7))
                  .Returns(seriesWorks);

            Subject.PreferGrabbedWorks(_item, remoteWork).Works.Should().Equal(english);
        }

        [Test]
        public void should_not_relink_regular_volume_to_grabbed_omnibus_of_same_number()
        {
            var seriesWorks = GivenEditions(out var japanese, out var english, out _);
            seriesWorks.Collections[1].EditionName = "3-in-1 Edition";

            Subject.PreferGrabbedWorks(_item, new Series(), seriesWorks, new List<Work> { japanese }).Should().Equal(japanese);
        }

        [Test]
        public void should_not_relink_volume_to_grabbed_volume_covering_far_more_chapters()
        {
            var seriesWorks = GivenEditions(out var japanese, out var english, out var chapter);
            seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = japanese.Id, ChildWorkId = chapter.Id });

            foreach (var id in new[] { 11, 12 })
            {
                seriesWorks.Works.Add(new Work { Id = id, Kind = WorkKind.Chapter, Number = id });
                seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = english.Id, ChildWorkId = id });
            }

            Subject.PreferGrabbedWorks(_item, new Series(), seriesWorks, new List<Work> { japanese }).Should().Equal(japanese);
        }

        private static SeriesWorks GivenEditions(out Work japanese, out Work english, out Work chapter)
        {
            japanese = new Work { Id = 4, Kind = WorkKind.Volume, Number = 1 };
            english = new Work { Id = 5, Kind = WorkKind.Volume, Number = 1 };
            chapter = new Work { Id = 10, Kind = WorkKind.Chapter, Number = 10 };

            var seriesWorks = new SeriesWorks();
            seriesWorks.Works.AddRange(new[] { japanese, english, chapter });
            seriesWorks.Collections.Add(new WorkCollection { Id = 1, Kind = WorkKind.Volume, Language = "ja" });
            seriesWorks.Collections.Add(new WorkCollection { Id = 2, Kind = WorkKind.Volume, Language = "en" });
            seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = 1, WorkId = japanese.Id });
            seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = 2, WorkId = english.Id });
            seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = english.Id, ChildWorkId = chapter.Id });

            return seriesWorks;
        }

        [Test]
        public void should_return_grabbed_language_when_title_has_no_info()
        {
            _item.Title = "Series Title";

            Subject.GetGrabbedLanguage(_item).Should().Be(Language.English);
        }

        [Test]
        public void should_return_null_without_item()
        {
            Subject.ParseTitle(null).Should().BeNull();
        }

        [Test]
        public void should_not_read_history_without_download_id()
        {
            _item.DownloadId = null;

            Subject.ParseTitle(_item).FallbackLanguage.Should().BeNull();

            Mocker.GetMock<IHistoryService>().Verify(v => v.Find(It.IsAny<string>(), It.IsAny<WorkHistoryEventType>()), Times.Never());
        }

        [TestCase("Series Title v05 (2023) (Digital) (Group Name)", null)]
        [TestCase("Series Title v05 (2023) (Japanese) (Digital) (Group Name)", "Japanese")]
        public void should_skip_original_language_fallback_of_untagged_grab(string grabbedTitle, string expected)
        {
            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.Find("download", WorkHistoryEventType.Grabbed))
                  .Returns(new List<WorkHistory> { new WorkHistory { WorkId = 5, SeriesId = 7, SourceTitle = grabbedTitle, Languages = new List<Language> { Language.Japanese } } });

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Series> { new Series { Id = 7, OriginalLanguage = Language.Japanese } });

            Subject.GetGrabbedLanguage(_item)?.Name.Should().Be(expected);
        }
    }
}
