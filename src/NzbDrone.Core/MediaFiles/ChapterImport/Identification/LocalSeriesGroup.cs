using System.Collections.Generic;
using NzbDrone.Core.Comic;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Identification
{
    public class LocalSeriesGroup
    {
        public LocalSeriesGroup(string key, List<LocalWorkEvidence> files)
        {
            Key = key;
            Files = files;
        }

        public string Key { get; }
        public List<LocalWorkEvidence> Files { get; }
        public List<ExternalLink> FolderLinks { get; set; } = new();
        public CandidateSeries Candidate { get; set; }
        public Distance Distance { get; set; }
        public IdentificationDecision Decision { get; set; }
        public bool Ambiguous { get; set; }
        public bool Mixed { get; set; }
        public List<string> Reasons { get; set; } = new();
        public Dictionary<string, Distance> WorkDistances { get; set; } = new();
        public Dictionary<string, string> TagConflicts { get; set; } = new();
        public string Reason => Reasons.Count > 0 ? string.Join("; ", Reasons) : null;

        public override string ToString()
        {
            return $"[{Key}] {Files.Count} files";
        }
    }
}
