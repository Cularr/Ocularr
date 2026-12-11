using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.OrganizerTests
{
    [TestFixture]
    public class FileNameSampleServiceFixture : CoreTest<FileNameSampleService>
    {
        [Test]
        public void should_use_comic_custom_formats_in_samples()
        {
            List<CustomFormat> customFormats = null;

            Mocker.GetMock<IBuildFileNames>()
                .Setup(s => s.BuildFileName(It.IsAny<List<Work>>(), It.IsAny<Series>(), It.IsAny<WorkFile>(), It.IsAny<string>(), It.IsAny<NamingConfig>(), It.IsAny<List<CustomFormat>>(), It.IsAny<WorkCollection>()))
                .Callback<List<Work>, Series, WorkFile, string, NamingConfig, List<CustomFormat>, WorkCollection>((_, _, _, _, _, formats, _) => customFormats = formats)
                .Returns("sample");

            Subject.GetHierarchicalSample(NamingConfig.Default);

            customFormats.Select(c => c.Name).Should().Equal("Colored", "English");
        }

        [Test]
        public void should_produce_valid_hierarchical_samples_when_renaming_is_off()
        {
            var namingConfig = NamingConfig.Default;
            namingConfig.RenameChapters = false;
            Mocker.SetConstant<IBuildFileNames>(Mocker.Resolve<FileNameBuilder>());
            var validation = new FileNameValidationService();

            validation.ValidateHierarchicalFilename(Subject.GetHierarchicalSample(namingConfig)).Should().BeNull();
            validation.ValidateHierarchicalFilename(Subject.GetMultiChapterSample(namingConfig)).Should().BeNull();
        }
    }
}
