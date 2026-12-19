using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Microsoft.AspNetCore.Http.HttpResults;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Commands;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Profiles.Editions;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;
using Ocularr.Api.V1.Series;

namespace NzbDrone.Api.Test.Series
{
    [TestFixture]
    public class SeriesEditorControllerFixture : TestBase<SeriesEditorController>
    {
        private List<NzbDrone.Core.Comic.Series> _series;

        [SetUp]
        public void Setup()
        {
            _series = new List<NzbDrone.Core.Comic.Series>
            {
                new() { Id = 1, Title = "One", QualityProfileId = 1, Language = Language.English, Tags = new HashSet<int>() },
                new() { Id = 2, Title = "Two", QualityProfileId = 1, Language = Language.German, Tags = new HashSet<int>() }
            };

            Mocker.GetMock<IQualityProfileService>()
                  .Setup(s => s.Exists(It.IsAny<int>()))
                  .Returns(true);

            Mocker.GetMock<IEditionProfileService>()
                  .Setup(s => s.Exists(It.IsAny<int>()))
                  .Returns(true);

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(It.IsAny<IEnumerable<int>>()))
                  .Returns(_series);

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.UpdateSeries(It.IsAny<List<NzbDrone.Core.Comic.Series>>(), It.IsAny<bool>()))
                  .Returns<List<NzbDrone.Core.Comic.Series>, bool>((s, _) => s);

            Mocker.GetMock<ISeriesTranslationService>()
                  .Setup(s => s.GetTranslations())
                  .Returns(new List<SeriesTranslation>());
        }

        private List<SeriesResource> Save(SeriesEditorResource resource)
        {
            var result = Subject.SaveAll(resource).Result as Ok<List<SeriesResource>>;

            return result.Value;
        }

        [Test]
        public void should_apply_language_only_to_series_whose_language_changed()
        {
            Save(new SeriesEditorResource { SeriesIds = new List<int> { 1, 2 }, Language = Language.German });

            Mocker.GetMock<IManageCommandQueue>()
                  .Verify(v => v.Push(It.Is<ApplySeriesLanguageCommand>(c => c.SeriesIds.SequenceEqual(new[] { 1 })), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()), Times.Once());
            Mocker.GetMock<IManageCommandQueue>()
                  .Verify(v => v.Push(It.IsAny<RefreshSeriesCommand>(), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()), Times.Never());
        }

        [TestCase(3)]
        [TestCase(0)]
        [TestCase(null)]
        public void should_apply_new_edition_profile_after_saving(int? profileId)
        {
            _series.ForEach(s => s.EditionProfileId = 1);

            Save(new SeriesEditorResource { SeriesIds = new List<int> { 1, 2 }, EditionProfileId = profileId, MoveFiles = true });

            _series.Should().OnlyContain(s => s.EditionProfileId == (profileId ?? 1));
            Mocker.GetMock<ISeriesService>().Verify(v => v.UpdateSeries(It.IsAny<List<NzbDrone.Core.Comic.Series>>(), true), Times.Once());
            Mocker.GetMock<IApplyEditionProfileService>().Verify(v => v.Apply(It.IsAny<NzbDrone.Core.Comic.Series>()), Times.Exactly(profileId.HasValue ? 2 : 0));
        }

        [Test]
        public void should_select_edition_before_saving_and_unmonitor_it_after_applying_profile()
        {
            var calls = new List<string>();
            _series.RemoveAt(1);

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.UpdateSeries(It.IsAny<List<NzbDrone.Core.Comic.Series>>(), true))
                  .Callback(() => calls.Add("save"))
                  .Returns(_series);
            Mocker.GetMock<IApplyEditionProfileService>().Setup(s => s.SelectEdition(_series[0])).Callback(() => calls.Add("select"));
            Mocker.GetMock<IApplyEditionProfileService>().Setup(s => s.Apply(_series[0])).Callback(() => calls.Add("apply"));
            Mocker.GetMock<IEditionMonitoredService>().Setup(s => s.SetSelectedEditionMonitored(_series[0], false)).Callback(() => calls.Add("unmonitor"));

            Save(new SeriesEditorResource { SeriesIds = new List<int> { 1 }, EditionProfileId = 3, Monitored = false, MoveFiles = true });

            calls.Should().Equal("select", "save", "apply", "unmonitor");
        }

        [Test]
        public void should_not_queue_anything_when_language_is_unchanged()
        {
            Save(new SeriesEditorResource { SeriesIds = new List<int> { 1, 2 }, Monitored = true });

            Mocker.GetMock<IManageCommandQueue>()
                  .Verify(v => v.Push(It.IsAny<Command>(), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()), Times.Never());
        }

        [Test]
        public void should_not_change_editions_when_saving_fails()
        {
            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.UpdateSeries(It.IsAny<List<NzbDrone.Core.Comic.Series>>(), It.IsAny<bool>()))
                  .Throws(new FluentValidation.ValidationException("Path is used by another series"));

            Assert.Throws<FluentValidation.ValidationException>(() => Save(new SeriesEditorResource { SeriesIds = new List<int> { 1, 2 }, Monitored = false }));

            Mocker.GetMock<IEditionMonitoredService>()
                  .Verify(v => v.SetSelectedEditionMonitored(It.IsAny<NzbDrone.Core.Comic.Series>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_save_series_with_new_edition_toggle_before_persisting_it()
        {
            _series.ForEach(s => s.SelectedCollection = new WorkCollection { Monitored = true });

            Save(new SeriesEditorResource { SeriesIds = new List<int> { 1, 2 }, Monitored = false });

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.UpdateSeries(It.Is<List<NzbDrone.Core.Comic.Series>>(l => l.All(s => !s.SelectedCollection.Value.Monitored)), It.IsAny<bool>()), Times.Once());
            Mocker.GetMock<IEditionMonitoredService>()
                  .Verify(v => v.SetSelectedEditionMonitored(It.IsAny<NzbDrone.Core.Comic.Series>(), false), Times.Exactly(2));
        }

        [Test]
        public void should_return_stored_translations()
        {
            Mocker.GetMock<ISeriesTranslationService>()
                  .Setup(s => s.GetTranslations())
                  .Returns(new List<SeriesTranslation>
                  {
                      new() { SeriesId = 2, Language = Language.Japanese, Title = "Futatsu" }
                  });

            var resources = Save(new SeriesEditorResource { SeriesIds = new List<int> { 1, 2 }, Monitored = true });

            resources.Single(r => r.Id == 2).Translations.Should().ContainSingle().Which.Title.Should().Be("Futatsu");
        }

        [Test]
        public void should_return_stored_external_links()
        {
            Mocker.GetMock<ISeriesExternalLinkService>()
                  .Setup(s => s.GetBySeriesId(2))
                  .Returns(new List<ExternalLink>
                  {
                      new() { SeriesId = 2, Name = "MangaUpdates", Url = "https://www.mangaupdates.com/series/two" }
                  });

            var resources = Save(new SeriesEditorResource { SeriesIds = new List<int> { 1, 2 }, Monitored = true });

            resources.Single(r => r.Id == 2).ExternalLinks.Should().ContainSingle().Which.Name.Should().Be("MangaUpdates");
        }
    }
}
