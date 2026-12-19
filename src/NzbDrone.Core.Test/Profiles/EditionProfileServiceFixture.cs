using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Commands;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Profiles.Editions;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Profiles
{
    [TestFixture]
    public class EditionProfileServiceFixture : DbTest<EditionProfileService, EditionProfile>
    {
        private List<EditionProfile> _profiles;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IEditionProfileRepository>(Mocker.Resolve<EditionProfileRepository>());
            Mocker.GetMock<ISeriesService>().Setup(s => s.GetAllSeries()).Returns(new List<Series>());
            Mocker.GetMock<IImportListFactory>().Setup(s => s.All()).Returns(new List<ImportListDefinition>());
            Mocker.GetMock<IRootFolderRepository>().Setup(s => s.All()).Returns(new List<RootFolder>());

            Subject.Handle(new ApplicationStartedEvent());
            Subject.Add(new EditionProfile { Name = "Second" });
            _profiles = Subject.All();
        }

        [Test]
        public void should_create_default_profile_only_once()
        {
            Subject.Handle(new ApplicationStartedEvent());

            Subject.All().Select(p => p.Name).Should().Equal("Default", "Second");
        }

        [Test]
        public void should_use_first_profile_when_none_is_assigned()
        {
            Subject.GetOrDefault(_profiles[1].Id).Name.Should().Be("Second");
            Subject.GetOrDefault(0).Name.Should().Be("Default");
        }

        [Test]
        public void should_apply_changed_profile()
        {
            Subject.Update(_profiles[1]);

            Mocker.GetMock<IManageCommandQueue>().Verify(v => v.Push(It.Is<ApplyEditionProfileCommand>(c => c.EditionProfileId == _profiles[1].Id), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()), Times.Once());
        }

        [TestCase(1, 0, 0)]
        [TestCase(0, 1, 0)]
        [TestCase(0, 0, 1)]
        public void should_not_delete_profile_in_use(int seriesProfile, int listProfile, int rootFolderProfile)
        {
            Mocker.GetMock<ISeriesService>().Setup(s => s.GetAllSeries()).Returns(new List<Series> { new() { EditionProfileId = seriesProfile } });
            Mocker.GetMock<IImportListFactory>().Setup(s => s.All()).Returns(new List<ImportListDefinition> { new() { EditionProfileId = listProfile } });
            Mocker.GetMock<IRootFolderRepository>().Setup(s => s.All()).Returns(new List<RootFolder> { new() { DefaultEditionProfileId = rootFolderProfile } });

            Assert.Throws<EditionProfileInUseException>(() => Subject.Delete(1));
            Subject.Delete(2);

            Subject.All().Select(p => p.Id).Should().Equal(1);
        }
    }
}
