using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.RootFolders;

namespace NzbDrone.Core.MediaFiles
{
    public interface IUnsortedFileResolver
    {
        List<string> ResolvePaths(string rootFolderPath, IEnumerable<string> relativeFiles);
        IReadOnlyDictionary<string, LocalWorkEvidence> ReadEvidence(List<string> paths);
        List<ImportDecision> GetImportDecisions(Series series, string rootFolderPath, IEnumerable<string> relativeFiles);
    }

    public class UnsortedFileResolver : IUnsortedFileResolver
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IEvidenceReader _evidenceReader;
        private readonly IEvidenceConsumerService _evidenceConsumerService;
        private readonly IMakeImportDecision _importDecisionMaker;
        private readonly Logger _logger;

        public UnsortedFileResolver(IDiskProvider diskProvider,
                                    IEvidenceReader evidenceReader,
                                    IEvidenceConsumerService evidenceConsumerService,
                                    IMakeImportDecision importDecisionMaker,
                                    Logger logger)
        {
            _diskProvider = diskProvider;
            _evidenceReader = evidenceReader;
            _evidenceConsumerService = evidenceConsumerService;
            _importDecisionMaker = importDecisionMaker;
            _logger = logger;
        }

        public List<string> ResolvePaths(string rootFolderPath, IEnumerable<string> relativeFiles)
        {
            var paths = new List<string>();

            foreach (var relativeFile in relativeFiles)
            {
                var path = ReservedFolders.ResolveUnsorted(rootFolderPath, relativeFile);

                if (path == null)
                {
                    _logger.Warn("Not importing {0}: it is not inside the unsorted folder of {1}", relativeFile, rootFolderPath);
                    continue;
                }

                paths.Add(path);
            }

            return paths;
        }

        public IReadOnlyDictionary<string, LocalWorkEvidence> ReadEvidence(List<string> paths)
        {
            return _evidenceConsumerService.Read(_evidenceReader.Read(paths), EvidencePurpose.ExistingFile).DistinctBy(e => e.Path).ToDictionary(e => e.Path);
        }

        public List<ImportDecision> GetImportDecisions(Series series, string rootFolderPath, IEnumerable<string> relativeFiles)
        {
            var paths = ResolvePaths(rootFolderPath, relativeFiles).Where(p => _diskProvider.FileExists(p) || _diskProvider.IsComicFolder(p)).ToList();

            if (paths.Count == 0)
            {
                return new List<ImportDecision>();
            }

            var evidence = ReadEvidence(paths);

            return paths.GroupBy(Path.GetDirectoryName)
                        .SelectMany(g => _importDecisionMaker.GetImportDecisions(g.ToList(), series, null, null, Parser.Parser.ParseTitle(Path.GetFileName(g.Key)), true, true, evidence) ?? new List<ImportDecision>())
                        .ToList();
        }
    }
}
