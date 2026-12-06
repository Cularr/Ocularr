using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Blocklisting;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Download;
using NzbDrone.Core.History;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.CustomFormats
{
    [TestFixture]
    public class CustomFormatCalculationServiceEditedFixture : CoreTest<CustomFormatCalculationService>
    {
        private const string Edited = "Series Title's v01-02 (Digital) (rocky93) (ED)";
        private const string EditedPack = "Other Series (2005-2007) (Digital) (KG Manga) (ED)";

        private Series _series;
        private CustomFormat _edited;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew().With(s => s.Title = "Series Title's").Build();
            _edited = new CustomFormat("Edited", new EditedSpecification());

            Mocker.GetMock<ICustomFormatService>()
                  .Setup(s => s.All())
                  .Returns(new List<CustomFormat> { _edited });
        }

        private WorkFile WorkFile(string sceneName)
        {
            return new WorkFile
            {
                SceneName = sceneName,
                RelativePath = "Series Title's - Vol01.cbz",
                Quality = new QualityModel(Quality.DigitalMQ),
                Languages = new List<Language> { Language.English }
            };
        }

        [Test]
        public void should_match_edited_release()
        {
            var remoteWork = new RemoteWork
            {
                ParsedWorkInfo = Parser.Parser.ParseTitle(Edited),
                Series = _series,
                Languages = new List<Language> { Language.English }
            };

            Subject.ParseCustomFormat(remoteWork, 0).Should().Contain(_edited);
        }

        [Test]
        public void should_match_work_file_with_edited_scene_name()
        {
            Subject.ParseCustomFormat(WorkFile(Edited), _series).Should().Contain(_edited);
        }

        [Test]
        public void should_use_edited_pack_folder_of_original_file_path()
        {
            var workFile = WorkFile(null);
            workFile.OriginalFilePath = $"{EditedPack}/Other Series v01.cbz";

            Subject.ParseCustomFormat(workFile, _series).Should().Contain(_edited);
        }

        [Test]
        public void should_use_edited_download_title_when_importing()
        {
            var localWork = new LocalWork
            {
                Series = _series,
                Path = $"/downloads/{EditedPack}/Other Series v01.cbz",
                Quality = new QualityModel(Quality.DigitalMQ),
                Languages = new List<Language> { Language.English },
                DownloadItem = new DownloadClientItem { Title = EditedPack }
            };

            Subject.ParseCustomFormat(localWork, "Other Series v01.cbz").Should().Contain(_edited);
        }

        [Test]
        public void should_not_match_unedited_work_file()
        {
            Subject.ParseCustomFormat(WorkFile("Series Title's v01-02 (Digital) (rocky93)"), _series).Should().BeEmpty();
        }

        [Test]
        public void should_match_edited_history_and_blocklist()
        {
            var history = new WorkHistory
            {
                SourceTitle = Edited,
                Quality = new QualityModel(Quality.DigitalMQ),
                Languages = new List<Language> { Language.English },
                Data = new Dictionary<string, string>()
            };

            var blocklist = new Blocklist
            {
                SourceTitle = Edited,
                Quality = new QualityModel(Quality.DigitalMQ),
                Languages = new List<Language> { Language.English }
            };

            Subject.ParseCustomFormat(history, _series).Should().Contain(_edited);
            Subject.ParseCustomFormat(blocklist, _series).Should().Contain(_edited);
        }
    }
}
