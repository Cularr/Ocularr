using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators.Augmenters.Quality
{
    public class AugmentQualityResult
    {
        public string Name { get; set; }
        public QualitySource Source { get; set; }
        public Confidence SourceConfidence { get; set; }
        public ResolutionTier Resolution { get; set; }
        public Confidence ResolutionConfidence { get; set; }
        public Revision Revision { get; set; }
        public Confidence RevisionConfidence { get; set; }

        public AugmentQualityResult(QualitySource source,
                                    Confidence sourceConfidence,
                                    ResolutionTier resolution,
                                    Confidence resolutionConfidence,
                                    Revision revision,
                                    Confidence revisionConfidence)
        {
            Source = source;
            SourceConfidence = sourceConfidence;
            Resolution = resolution;
            ResolutionConfidence = resolutionConfidence;
            Revision = revision;
            RevisionConfidence = revisionConfidence;
        }

        public static AugmentQualityResult SourceOnly(QualitySource source, Confidence sourceConfidence)
        {
            return new AugmentQualityResult(source, sourceConfidence, ResolutionTier.Unknown, Confidence.Default, null, Confidence.Default);
        }

        public static AugmentQualityResult ResolutionOnly(ResolutionTier resolution, Confidence resolutionConfidence)
        {
            return new AugmentQualityResult(QualitySource.Unknown, Confidence.Default, resolution, resolutionConfidence, null, Confidence.Default);
        }

        public static AugmentQualityResult SourceAndResolutionOnly(QualitySource source, Confidence sourceConfidence, ResolutionTier resolution, Confidence resolutionConfidence)
        {
            return new AugmentQualityResult(source, sourceConfidence, resolution, resolutionConfidence, null, Confidence.Default);
        }
    }
}
