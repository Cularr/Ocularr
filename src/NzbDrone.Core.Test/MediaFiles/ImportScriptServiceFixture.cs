using System.Collections.Generic;
using System.Collections.Specialized;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Processes;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Tags;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ImportScriptServiceFixture : CoreTest<ImportScriptService>
    {
        private LocalWork _localWork;

        [SetUp]
        public void Setup()
        {
            _localWork = new LocalWork
            {
                Series = Builder<Series>.CreateNew()
                    .With(s => s.OriginalLanguage = Language.Japanese)
                    .With(s => s.Genres = new List<string>())
                    .With(s => s.Tags = new HashSet<int>())
                    .With(s => s.Path = @"C:\Test\Series".AsOsAgnostic())
                    .Build(),
                Works = new List<Work> { Builder<Work>.CreateNew().Build() },
                Quality = new QualityModel(Quality.WebRipELQ),
                OldFiles = new List<DeletedWorkFile>()
            };

            Mocker.GetMock<IConfigService>()
                .SetupGet(s => s.UseScriptImport)
                .Returns(true);

            Mocker.GetMock<IConfigService>()
                .SetupGet(s => s.ScriptImportPath)
                .Returns("import.sh");

            Mocker.GetMock<IProcessProvider>()
                .Setup(s => s.StartAndCapture(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<StringDictionary>()))
                .Returns(new ProcessOutput());

            Mocker.GetMock<ITagRepository>()
                .Setup(s => s.GetTags(It.IsAny<HashSet<int>>()))
                .Returns(new List<Tag>());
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

            Subject.TryImport(@"C:\Test\Download\source.cbz".AsOsAgnostic(), @"C:\Test\Series\destination.cbz".AsOsAgnostic(), _localWork, new WorkFile(), TransferMode.Move);

            Mocker.GetMock<IProcessProvider>()
                .Verify(v => v.StartAndCapture("import.sh", It.IsAny<string>(), It.Is<StringDictionary>(d => d["Ocularr_Series_MyAnimeListId"] == "1")), Times.Once());
        }
    }
}
