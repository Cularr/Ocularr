using System.Collections.Generic;
using System.IO;
using System.Linq;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.RootFolders;

namespace NzbDrone.Core.MediaFiles
{
    public interface IUnsortedFilesImportService
    {
        List<ImportResult> ProcessFiles(List<string> paths, ImportMode importMode, Series series, IReadOnlyDictionary<string, LocalWorkEvidence> evidence);
    }

    public class UnsortedFilesImportService : IUnsortedFilesImportService
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IImportFileCheck _importFileCheck;
        private readonly IChapterBatchImporter _chapterBatchImporter;
        private readonly IDownloadedChaptersImportService _downloadedChaptersImportService;

        public UnsortedFilesImportService(IDiskProvider diskProvider,
                                          IImportFileCheck importFileCheck,
                                          IChapterBatchImporter chapterBatchImporter,
                                          IDownloadedChaptersImportService downloadedChaptersImportService)
        {
            _diskProvider = diskProvider;
            _importFileCheck = importFileCheck;
            _chapterBatchImporter = chapterBatchImporter;
            _downloadedChaptersImportService = downloadedChaptersImportService;
        }

        public List<ImportResult> ProcessFiles(List<string> paths, ImportMode importMode, Series series, IReadOnlyDictionary<string, LocalWorkEvidence> evidence)
        {
            var results = new List<ImportResult>();
            var accepted = new List<string>();

            foreach (var path in paths)
            {
                if (_diskProvider.FileExists(path))
                {
                    var rejection = _importFileCheck.Check(new FileInfo(path), null);

                    if (rejection == null)
                    {
                        accepted.Add(path);
                    }
                    else
                    {
                        results.Add(rejection);
                    }
                }
                else if (_diskProvider.IsComicFolder(path))
                {
                    if (_diskProvider.IsMediaLocked(path))
                    {
                        results.Add(_importFileCheck.LockedResult(path));
                    }
                    else
                    {
                        accepted.Add(path);
                    }
                }
                else
                {
                    results.AddRange(_downloadedChaptersImportService.ProcessPath(path, importMode, series));
                }
            }

            if (accepted.Count > 0)
            {
                var batches = accepted.GroupBy(Path.GetDirectoryName).Select(g => new ChapterImportBatch(Parser.Parser.ParseTitle(Path.GetFileName(g.Key)), g.ToList()));
                var imported = _chapterBatchImporter.Import(batches, importMode, series, null, null, evidence);

                results.AddRange(imported);

                if (importMode == ImportMode.Move && imported.Any(i => i.Result == ImportResultType.Imported))
                {
                    accepted.Select(Path.GetDirectoryName).Distinct().OrderByDescending(f => f.Length).ToList().ForEach(DeleteEmptyUnsortedFolder);
                }
            }

            return results;
        }

        private void DeleteEmptyUnsortedFolder(string folder)
        {
            if (!ReservedFolders.IsInside(folder, ReservedFolders.Unsorted) || ReservedFolders.IsReserved(Path.GetFileName(folder)) ||
                !_diskProvider.FolderExists(folder) || _diskProvider.GetFiles(folder, true).Any())
            {
                return;
            }

            _diskProvider.DeleteFolder(folder, true);
        }
    }
}
