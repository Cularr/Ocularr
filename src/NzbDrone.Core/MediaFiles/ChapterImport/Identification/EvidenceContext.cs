namespace NzbDrone.Core.MediaFiles.ChapterImport.Identification
{
    public enum EvidenceStage
    {
        Read,
        Recheck
    }

    public enum EvidencePurpose
    {
        Browse,
        NewDownload,
        ExistingFile
    }

    public class EvidenceContext
    {
        public EvidenceStage Stage { get; set; }
        public EvidencePurpose Purpose { get; set; }
        public LocalSeriesGroup Group { get; set; }
    }
}
