using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.Extras.Metadata;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Identification
{
    public interface IEvidenceConsumerService
    {
        List<LocalWorkEvidence> Read(List<LocalWorkEvidence> files, EvidencePurpose purpose);
        bool Recheck(LocalSeriesGroup group, EvidencePurpose purpose);
    }

    public class EvidenceConsumerService : IEvidenceConsumerService
    {
        private readonly IMetadataFactory _metadataFactory;
        private readonly Logger _logger;

        public EvidenceConsumerService(IMetadataFactory metadataFactory, Logger logger)
        {
            _metadataFactory = metadataFactory;
            _logger = logger;
        }

        public List<LocalWorkEvidence> Read(List<LocalWorkEvidence> files, EvidencePurpose purpose)
        {
            var consumers = Consumers();

            if (consumers.Count == 0)
            {
                return files;
            }

            var context = new EvidenceContext { Stage = EvidenceStage.Read, Purpose = purpose };

            return files.Select(f => Apply(consumers, f, context)).ToList();
        }

        public bool Recheck(LocalSeriesGroup group, EvidencePurpose purpose)
        {
            var weak = group.Decision == IdentificationDecision.Automatic
                ? group.Files.Where(f => group.WorkDistances.TryGetValue(f.Path, out var distance) && distance.NormalizedDistance() > SeriesIdentificationService.WorkThreshold).ToList()
                : group.Files.ToList();
            var consumers = weak.Count == 0 ? new List<IMetadata>() : Consumers();

            if (consumers.Count == 0)
            {
                return false;
            }

            var context = new EvidenceContext { Stage = EvidenceStage.Recheck, Purpose = purpose, Group = group };
            var changed = false;

            foreach (var file in weak)
            {
                var result = Apply(consumers, file, context);

                if (!ReferenceEquals(result, file))
                {
                    group.Files[group.Files.IndexOf(file)] = result;
                    changed = true;
                }
            }

            return changed;
        }

        private List<IMetadata> Consumers()
        {
            return _metadataFactory.Enabled().Where(c => c is IMetadataEvidence).OrderBy(c => c.Definition.Id).ToList();
        }

        private LocalWorkEvidence Apply(List<IMetadata> consumers, LocalWorkEvidence file, EvidenceContext context)
        {
            var current = file;

            foreach (var consumer in consumers)
            {
                try
                {
                    var result = ((IMetadataEvidence)consumer).Evidence(current.Copy(), context);

                    if (result == null)
                    {
                        continue;
                    }

                    result.Path = file.Path;
                    result.FileVersion = file.FileVersion;

                    if (result.ToJson() != current.ToJson())
                    {
                        result.Overrides = current.Overrides | (result.Volume != current.Volume ? EvidenceOverrides.Volume : EvidenceOverrides.None) |
                                            (result.Number != current.Number ? EvidenceOverrides.Number : EvidenceOverrides.None);
                        result.FileInfo = result.Overrides == EvidenceOverrides.None ? result.FileInfo : (result.FileInfo?.JsonClone() ?? new ParsedWorkInfo { ChapterNumbers = [], AbsoluteChapterNumbers = [] }).ApplyOverrides(result);
                        result.Sources |= EvidenceSources.Consumer;
                        current = result;
                    }
                }
                catch (Exception ex)
                {
                    _logger.Warn(ex, "{0} was unable to add evidence for {1}", consumer.Name, file.Path);
                }
            }

            return current;
        }
    }
}
