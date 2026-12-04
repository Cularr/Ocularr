using NzbDrone.Core.MediaFiles.ChapterImport.Identification;

namespace NzbDrone.Core.Extras.Metadata
{
    public interface IMetadataEvidence
    {
        LocalWorkEvidence Evidence(LocalWorkEvidence evidence, EvidenceContext context);
    }
}
