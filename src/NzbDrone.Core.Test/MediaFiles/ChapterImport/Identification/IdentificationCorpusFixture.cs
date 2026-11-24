using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Identification
{
    [TestFixture]
    public class IdentificationCorpusFixture : CoreTest<SeriesIdentificationService>
    {
        private static readonly JsonSerializerOptions Options = new()
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };

        public class CorpusCandidate
        {
            public Series Series { get; set; }
            public List<Work> Works { get; set; }
        }

        public class CorpusCase
        {
            public List<LocalWorkEvidence> Files { get; set; }
            public List<CorpusCandidate> Candidates { get; set; }
            public IdentificationDecision? Decision { get; set; }
            public string Series { get; set; }
            public string Reason { get; set; }
            public bool NotAutomatic { get; set; }
        }

        private static IEnumerable<string> Cases()
        {
            return Directory.GetFiles(Path.Combine(TestContext.CurrentContext.TestDirectory, "Files", "Identification"), "*.json")
                            .Select(Path.GetFileName)
                            .OrderBy(f => f);
        }

        private static CorpusCase Load(string name)
        {
            var corpus = JsonSerializer.Deserialize<CorpusCase>(File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "Files", "Identification", name)), Options);

            foreach (var file in corpus.Files)
            {
                var fileName = Path.GetFileName(file.Path);
                file.FileInfo = Parser.Parser.ParsePath(fileName) ?? Parser.Parser.ParseVolumeTitle(fileName);
            }

            return corpus;
        }

        private static CandidateSeries ToCandidate(CorpusCandidate recorded, List<LocalWorkEvidence> files)
        {
            return new CandidateSeries(recorded.Series)
            {
                MappedWorks = files.ToDictionary(f => f.Path, f => recorded.Works.Where(w => f.FileInfo?.VolumeNumbers.Contains(w.VolumeNumber ?? -1) == true).ToList())
            };
        }

        [TestCaseSource(nameof(Cases))]
        public void should_match_recorded_decision(string name)
        {
            var corpus = Load(name);
            var group = new LocalSeriesGroup("corpus", corpus.Files);

            Subject.Decide(group, corpus.Candidates.Select(c => ToCandidate(c, corpus.Files)).ToList());

            if (corpus.NotAutomatic)
            {
                group.Decision.Should().NotBe(IdentificationDecision.Automatic);
                return;
            }

            group.Decision.Should().Be(corpus.Decision, group.Reason);
            group.Candidate?.Series.Title.Should().Be(corpus.Series);

            if (corpus.Reason != null)
            {
                group.Reasons.Should().Contain(corpus.Reason);
            }
        }
    }
}
