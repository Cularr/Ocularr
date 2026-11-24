using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.AutoTagging;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Download;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Profiles.Delay;
using NzbDrone.Core.Profiles.Releases;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Tags;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.TagTests
{
    [TestFixture]
    public class TagServiceFixture : CoreTest<TagService>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<ITagRepository>().Setup(s => s.Get(1)).Returns(new Tag { Id = 1, Label = "manga" });
            Mocker.GetMock<ITagRepository>().Setup(s => s.All()).Returns(new List<Tag> { new Tag { Id = 1, Label = "manga" } });
            Mocker.GetMock<IDelayProfileService>().Setup(s => s.AllForTag(It.IsAny<int>())).Returns(new List<DelayProfile>());
            Mocker.GetMock<IDelayProfileService>().Setup(s => s.All()).Returns(new List<DelayProfile>());
            Mocker.GetMock<IImportListFactory>().Setup(s => s.AllForTag(It.IsAny<int>())).Returns(new List<ImportListDefinition>());
            Mocker.GetMock<IImportListFactory>().Setup(s => s.All()).Returns(new List<ImportListDefinition>());
            Mocker.GetMock<INotificationFactory>().Setup(s => s.AllForTag(It.IsAny<int>())).Returns(new List<NotificationDefinition>());
            Mocker.GetMock<INotificationFactory>().Setup(s => s.All()).Returns(new List<NotificationDefinition>());
            Mocker.GetMock<IReleaseProfileService>().Setup(s => s.AllForTag(It.IsAny<int>())).Returns(new List<ReleaseProfile>());
            Mocker.GetMock<IReleaseProfileService>().Setup(s => s.AllExcludedForTag(It.IsAny<int>())).Returns(new List<ReleaseProfile>());
            Mocker.GetMock<IReleaseProfileService>().Setup(s => s.All()).Returns(new List<ReleaseProfile>());
            Mocker.GetMock<ISeriesService>().Setup(s => s.AllForTag(It.IsAny<int>())).Returns(new List<Series>());
            Mocker.GetMock<ISeriesService>().Setup(s => s.GetAllSeriesTags()).Returns(new Dictionary<int, List<int>>());
            Mocker.GetMock<IIndexerFactory>().Setup(s => s.AllForTag(It.IsAny<int>())).Returns(new List<IndexerDefinition>());
            Mocker.GetMock<IIndexerFactory>().Setup(s => s.All()).Returns(new List<IndexerDefinition>());
            Mocker.GetMock<IAutoTaggingService>().Setup(s => s.AllForTag(It.IsAny<int>())).Returns(new List<AutoTag>());
            Mocker.GetMock<IAutoTaggingService>().Setup(s => s.All()).Returns(new List<AutoTag>());
            Mocker.GetMock<IDownloadClientFactory>().Setup(s => s.AllForTag(It.IsAny<int>())).Returns(new List<DownloadClientDefinition>());
            Mocker.GetMock<IDownloadClientFactory>().Setup(s => s.All()).Returns(new List<DownloadClientDefinition>());
            Mocker.GetMock<IRootFolderRepository>().Setup(s => s.All()).Returns(new List<RootFolder> { new RootFolder { Id = 3, DefaultTags = new HashSet<int> { 1 } } });
        }

        [Test]
        public void should_count_tag_used_by_root_folder_default_as_in_use()
        {
            Subject.Details(1).RootFolderIds.Should().Equal(3);
            Subject.Details(1).InUse.Should().BeTrue();
        }

        [Test]
        public void should_list_root_folder_defaults_in_all_tag_details()
        {
            Subject.Details().Should().ContainSingle().Which.RootFolderIds.Should().Equal(3);
        }

        [Test]
        public void should_not_delete_tag_used_by_root_folder_default()
        {
            Assert.Throws<ModelConflictException>(() => Subject.Delete(1));

            Mocker.GetMock<ITagRepository>().Verify(v => v.Delete(It.IsAny<int>()), Times.Never());
        }
    }
}
