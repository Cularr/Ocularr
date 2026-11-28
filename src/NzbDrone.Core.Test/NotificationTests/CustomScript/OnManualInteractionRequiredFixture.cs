using System.Collections.Generic;
using System.Collections.Specialized;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Processes;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Notifications.CustomScript;
using NzbDrone.Core.Tags;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.NotificationTests.CustomScript
{
    [TestFixture]
    public class OnManualInteractionRequiredFixture : CoreTest<Notifications.CustomScript.CustomScript>
    {
        private ManualInteractionRequiredMessage _manualInteractionRequiredMessage;

        [SetUp]
        public void Setup()
        {
            _manualInteractionRequiredMessage = Builder<ManualInteractionRequiredMessage>.CreateNew()
                .With(m => m.Series = Builder<Series>.CreateNew().Build())
                .With(m => m.TrackedDownload = Builder<TrackedDownload>.CreateNew().Build())
                .Build();

            Subject.Definition = new NotificationDefinition();
            Subject.Definition.Settings = new CustomScriptSettings
                                          {
                                              Path = "test.sh"
                                          };

            Mocker.GetMock<IProcessProvider>()
                .Setup(s => s.StartAndCapture(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<StringDictionary>()))
                .Returns(new ProcessOutput());

            Mocker.GetMock<ISeriesExternalLinkService>()
                .Setup(s => s.GetBySeriesId(It.IsAny<int>()))
                .Returns(new List<ExternalLink>());

            Mocker.GetMock<ITagRepository>()
                .Setup(s => s.GetTags(It.IsAny<HashSet<int>>()))
                .Returns(new List<Tag>());
        }

        [Test]
        public void should_not_throw_when_series_is_null()
        {
            _manualInteractionRequiredMessage.Series = null;

            Subject.OnManualInteractionRequired(_manualInteractionRequiredMessage);

            Mocker.GetMock<IProcessProvider>()
                .Verify(v => v.StartAndCapture(It.IsAny<string>(), It.IsAny<string>(), It.Is<StringDictionary>(d => !d.ContainsKey("Ocularr_Series_Id"))), Times.Once());
        }

        [Test]
        public void should_use_first_link_when_series_has_several_links_from_one_provider()
        {
            Mocker.GetMock<ISeriesExternalLinkService>()
                .Setup(s => s.GetBySeriesId(It.IsAny<int>()))
                .Returns(new List<ExternalLink>
                {
                    new ExternalLink { Name = "MyAnimeList", ExternalId = "1" },
                    new ExternalLink { Name = "MyAnimeList", ExternalId = "2" }
                });

            Subject.OnManualInteractionRequired(_manualInteractionRequiredMessage);

            Mocker.GetMock<IProcessProvider>()
                .Verify(v => v.StartAndCapture(It.IsAny<string>(), It.IsAny<string>(), It.Is<StringDictionary>(d => d["Ocularr_Series_MyAnimeListId"] == "1")), Times.Once());
        }

        [Test]
        public void should_add_series_type()
        {
            _manualInteractionRequiredMessage.Series.SeriesType = SeriesType.Manhwa;

            Subject.OnManualInteractionRequired(_manualInteractionRequiredMessage);

            Mocker.GetMock<IProcessProvider>()
                .Verify(v => v.StartAndCapture(It.IsAny<string>(), It.IsAny<string>(), It.Is<StringDictionary>(d => d["Ocularr_Series_Type"] == "Manhwa")), Times.Once());
        }

        [Test]
        public void should_not_throw_when_tracked_download_item_is_null()
        {
            _manualInteractionRequiredMessage.TrackedDownload.DownloadItem = null;

            Subject.OnManualInteractionRequired(_manualInteractionRequiredMessage);

            Mocker.GetMock<IProcessProvider>()
                .Verify(v => v.StartAndCapture(It.IsAny<string>(), It.IsAny<string>(), It.Is<StringDictionary>(d => d["Ocularr_Download_Title"] == string.Empty && d["Ocularr_Download_Size"] == string.Empty)), Times.Once());
        }
    }
}
