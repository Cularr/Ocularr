using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Download;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.ChapterImport.Manual;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Manual
{
    public partial class ManualImportServiceFixture
    {
        private void GivenRejections(params ImportRejection[] rejections)
        {
            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetDecision(It.IsAny<LocalWork>(), It.IsAny<DownloadClientItem>()))
                  .Returns<LocalWork, DownloadClientItem>((l, _) => new ImportDecision(l, rejections));
        }

        private ManualImportItem ReprocessPickedChapter()
        {
            return Subject.ReprocessItem(@"C:\Test\Downloads\Series.Title.v01-v03\Series Title 005 (RlsGrp).cbz".AsOsAgnostic(), null, _series.Id, 2, new List<int> { 10 }, null, new QualityModel(Quality.Unknown), new List<Language> { Language.Unknown }, 0, ReleaseType.MultiVolumePack);
        }

        [Test]
        public void should_drop_multi_volume_rejection_when_chapters_were_picked()
        {
            GivenRejections(new ImportRejection(ImportRejectionReason.MultiVolume, "Unable to determine volume"));

            ReprocessPickedChapter().Rejections.Should().BeEmpty();
        }

        [Test]
        public void should_keep_other_rejections_when_chapters_were_picked()
        {
            GivenRejections(new ImportRejection(ImportRejectionReason.MultiVolume, "Unable to determine volume"),
                            new ImportRejection(ImportRejectionReason.Sample, "Sample"));

            ReprocessPickedChapter().Rejections.Select(r => r.Reason).Should().Equal(ImportRejectionReason.Sample);
        }
    }
}
