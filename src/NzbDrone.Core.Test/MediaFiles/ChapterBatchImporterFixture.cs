using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ChapterBatchImporterFixture : CoreTest<ChapterBatchImporter>
    {
        private readonly Series _series = new Series { Id = 1, Title = "One Piece" };
        private List<ImportDecision> _imported;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<ISplitChapterGroupingService>(new SplitChapterGroupingService(TestLogger));

            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetImportDecisions(It.IsAny<List<string>>(), _series, null, null, It.IsAny<ParsedWorkInfo>(), true, true, It.IsAny<IReadOnlyDictionary<string, LocalWorkEvidence>>()))
                  .Returns<List<string>, Series, DownloadClientItem, ParsedWorkInfo, ParsedWorkInfo, bool, bool, IReadOnlyDictionary<string, LocalWorkEvidence>>((files, series, _, _, _, _, _, _) => files.Select(f => Part(f, series)).ToList());

            Mocker.GetMock<IImportApprovedChapters>()
                  .Setup(s => s.Import(It.IsAny<List<ImportDecision>>(), true, null, ImportMode.Auto))
                  .Callback<List<ImportDecision>, bool, DownloadClientItem, ImportMode>((d, _, _, _) => _imported = d)
                  .Returns(new List<ImportResult>());
        }

        private static ImportDecision Part(string path, Series series)
        {
            var localWork = new LocalWork { Path = path, Series = series, FileChapterInfo = Parser.Parser.ParseTitle(System.IO.Path.GetFileNameWithoutExtension(path)) };

            return new ImportDecision(localWork, new ImportRejection(ImportRejectionReason.SplitChapterDuplicate, "duplicate"));
        }

        [Test]
        public void should_approve_complete_split_replacement_spread_over_folders()
        {
            var batches = new[] { 1, 2 }.Select(p => new ChapterImportBatch(null, new List<string> { $@"C:\Comics\One Piece\Part {p}\One Piece v03 Ch.115.Part.{p}.of.2.cbz".AsOsAgnostic() }));

            Subject.Import(batches, ImportMode.Auto, _series, null, null, null);

            _imported.Should().HaveCount(2);
            _imported.Should().OnlyContain(d => d.Approved);
        }

        [Test]
        public void should_hand_evidence_to_decisions()
        {
            var file = @"C:\Comics\One Piece\One Piece v03 Ch.115.cbz".AsOsAgnostic();
            var evidence = new Dictionary<string, LocalWorkEvidence> { { file, new LocalWorkEvidence { Path = file } } };

            Subject.Import(new[] { new ChapterImportBatch(null, new List<string> { file }) }, ImportMode.Auto, _series, null, null, evidence);

            Mocker.GetMock<IMakeImportDecision>()
                  .Verify(s => s.GetImportDecisions(It.IsAny<List<string>>(), _series, null, null, null, true, true, It.Is<IReadOnlyDictionary<string, LocalWorkEvidence>>(e => e[file] == evidence[file])), Times.Once());
        }
    }
}
