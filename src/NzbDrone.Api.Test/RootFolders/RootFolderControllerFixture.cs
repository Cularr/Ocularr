using System.Collections.Generic;
using FluentAssertions;
using FluentValidation.TestHelper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Validation;
using NzbDrone.Core.Validation.Paths;
using NzbDrone.SignalR;
using NzbDrone.Test.Common;
using Ocularr.Api.V1.RootFolders;

namespace NzbDrone.Api.Test.RootFolders
{
    [TestFixture]
    public class RootFolderControllerFixture : TestBase<RootFolderControllerFixture.TestController>
    {
        public class TestController : RootFolderController
        {
            public TestController(IRootFolderService rootFolderService,
                                  IBroadcastSignalRMessage signalRBroadcaster,
                                  RootFolderValidator rootFolderValidator,
                                  PathExistsValidator pathExistsValidator,
                                  MappedNetworkDriveValidator mappedNetworkDriveValidator,
                                  RecycleBinValidator recycleBinValidator,
                                  StartupFolderValidator startupFolderValidator,
                                  SystemFolderValidator systemFolderValidator,
                                  FolderWritableValidator folderWritableValidator,
                                  QualityProfileExistsValidator qualityProfileExistsValidator,
                                  EditionProfileExistsValidator editionProfileExistsValidator)
                : base(rootFolderService, signalRBroadcaster, rootFolderValidator, pathExistsValidator, mappedNetworkDriveValidator, recycleBinValidator, startupFolderValidator, systemFolderValidator, folderWritableValidator, qualityProfileExistsValidator, editionProfileExistsValidator)
            {
            }

            public TestValidationResult<RootFolderResource> ValidateShared(RootFolderResource resource)
            {
                return SharedValidator.TestValidate(resource);
            }

            public TestValidationResult<RootFolderResource> ValidatePut(RootFolderResource resource)
            {
                return PutValidator.TestValidate(resource);
            }

            public TestValidationResult<RootFolderResource> ValidatePost(RootFolderResource resource)
            {
                return PostValidator.TestValidate(resource);
            }
        }

        private readonly string _path = @"C:\Comics".AsOsAgnostic();

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IAppFolderInfo>().SetupGet(s => s.StartUpFolder).Returns(@"C:\Ocularr".AsOsAgnostic());
            Mocker.GetMock<IAppFolderInfo>().SetupGet(s => s.AppDataFolder).Returns(@"C:\Ocularr\Data".AsOsAgnostic());
            Mocker.GetMock<IRootFolderService>().Setup(s => s.Get(1, It.IsAny<bool>(), It.IsAny<bool>())).Returns(new RootFolder { Id = 1, Path = _path });
        }

        private RootFolderResource Resource(int qualityProfileId)
        {
            return new RootFolderResource
            {
                Id = 1,
                Path = _path,
                DefaultQualityProfileId = qualityProfileId,
                DefaultMonitorOption = MonitorTypes.Future,
                DefaultNewItemMonitorOption = NewItemMonitorTypes.None,
                DefaultTags = new HashSet<int> { 2 }
            };
        }

        [Test]
        public void should_map_add_defaults()
        {
            var model = Resource(3).ToModel();

            model.DefaultQualityProfileId.Should().Be(3);
            model.DefaultMonitorOption.Should().Be(MonitorTypes.Future);
            model.DefaultNewItemMonitorOption.Should().Be(NewItemMonitorTypes.None);
            model.DefaultTags.Should().Equal(2);

            var resource = model.ToResource();

            resource.DefaultQualityProfileId.Should().Be(3);
            resource.DefaultMonitorOption.Should().Be(MonitorTypes.Future);
            resource.DefaultNewItemMonitorOption.Should().Be(NewItemMonitorTypes.None);
            resource.DefaultTags.Should().Equal(2);
        }

        [Test]
        public void should_map_unsorted_items()
        {
            var item = new UnsortedItem { Name = "Series Title", GroupKey = "title:seriestitle", Files = new List<string> { ".unsorted/Series Title 001.cbz" } };

            new RootFolder { Path = _path, UnsortedItems = new List<UnsortedItem> { item } }.ToResource().UnsortedItems.Should().Equal(item);
        }

        [Test]
        public void should_update_root_folder_defaults()
        {
            Mocker.GetMock<IRootFolderService>().Setup(s => s.Update(It.IsAny<RootFolder>())).Returns<RootFolder>(r => r);
            Subject.Url = Mock.Of<IUrlHelper>();

            Subject.UpdateRootFolder(Resource(3));

            Mocker.GetMock<IRootFolderService>().Verify(s => s.Update(It.Is<RootFolder>(r => r.Id == 1 && r.DefaultQualityProfileId == 3 && r.DefaultTags.Contains(2))), Times.Once());
            Mocker.GetMock<IRootFolderService>().Verify(s => s.Get(1, It.IsAny<bool>(), true), Times.Never());
        }

        [Test]
        public void should_list_unsorted_items_only_when_reading_root_folder()
        {
            Mocker.GetMock<IRootFolderService>().Setup(s => s.Get(1, It.IsAny<bool>(), It.IsAny<bool>())).Returns(new RootFolder { Id = 1, Path = _path });
            Subject.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { Request = { Method = HttpMethods.Get } } };

            Subject.GetResourceByIdWithErrorHandler(1);

            Mocker.GetMock<IRootFolderService>().Verify(s => s.Get(1, It.IsAny<bool>(), true), Times.Once());
        }

        [Test]
        public void should_reject_unknown_quality_profile()
        {
            Mocker.GetMock<IQualityProfileService>().Setup(s => s.Exists(9)).Returns(false);

            Subject.ValidateShared(Resource(9)).ShouldHaveValidationErrorFor(r => r.DefaultQualityProfileId);
        }

        [Test]
        public void should_accept_existing_or_no_quality_profile()
        {
            Mocker.GetMock<IQualityProfileService>().Setup(s => s.Exists(3)).Returns(true);

            Subject.ValidateShared(Resource(3)).ShouldNotHaveValidationErrorFor(r => r.DefaultQualityProfileId);
            Subject.ValidateShared(Resource(0)).ShouldNotHaveValidationErrorFor(r => r.DefaultQualityProfileId);
        }

        [Test]
        public void should_not_reject_own_path_when_updating()
        {
            Mocker.GetMock<IRootFolderService>().Setup(s => s.All()).Returns(new List<RootFolder> { new RootFolder { Id = 1, Path = _path } });

            Subject.ValidatePut(Resource(0)).ShouldNotHaveValidationErrorFor(r => r.Path);
            Subject.ValidatePost(Resource(0)).ShouldHaveValidationErrorFor(r => r.Path);
        }
    }
}
