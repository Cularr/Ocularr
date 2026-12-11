using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Organizer;
using NzbDrone.Test.Common;
using Ocularr.Api.V1.Series;

namespace NzbDrone.Api.Test.Series
{
    [TestFixture]
    public class SeriesFolderControllerFixture : TestBase<SeriesFolderController>
    {
        [Test]
        public void should_use_main_title_for_language_without_translation()
        {
            var series = new NzbDrone.Core.Comic.Series { Id = 1, Title = "Series Title JA", MainTitle = "Series Title", Language = Language.Japanese };

            Mocker.GetMock<ISeriesService>().Setup(s => s.GetSeries(1)).Returns(series);
            Mocker.GetMock<ISeriesTranslationService>()
                  .Setup(s => s.GetTranslations(1))
                  .Returns(new List<SeriesTranslation> { new() { Language = Language.Japanese, Title = "Series Title JA" } });
            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.GetSeriesFolder(series, It.IsAny<string>(), null))
                  .Returns<NzbDrone.Core.Comic.Series, string, NamingConfig>((_, title, _) => title);

            Subject.GetFolder(1, Language.Hindi.Id).Value.Folder.Should().Be("Series Title");
        }
    }
}
