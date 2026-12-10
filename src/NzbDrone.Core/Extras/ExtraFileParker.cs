using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Extras.Files;
using NzbDrone.Core.Extras.Metadata.Files;
using NzbDrone.Core.Extras.Others;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Extras
{
    public interface IParkExtraFiles
    {
        void Park(Series series, List<WorkFile> workFiles);
    }

    public class ExtraFileParker : IParkExtraFiles
    {
        private readonly IMetadataFileService _metadataFileService;
        private readonly IOtherExtraFileService _otherExtraFileService;
        private readonly IDiskProvider _diskProvider;
        private readonly Logger _logger;

        public ExtraFileParker(IMetadataFileService metadataFileService,
                               IOtherExtraFileService otherExtraFileService,
                               IDiskProvider diskProvider,
                               Logger logger)
        {
            _metadataFileService = metadataFileService;
            _otherExtraFileService = otherExtraFileService;
            _diskProvider = diskProvider;
            _logger = logger;
        }

        public void Park(Series series, List<WorkFile> workFiles)
        {
            Park(series, workFiles, _metadataFileService);
            Park(series, workFiles, _otherExtraFileService);
        }

        private void Park<TExtraFile>(Series series, List<WorkFile> workFiles, IExtraFileService<TExtraFile> extraFileService)
            where TExtraFile : ExtraFile, new()
        {
            var parked = new List<TExtraFile>();

            foreach (var extraFile in workFiles.SelectMany(f => extraFileService.GetFilesByWorkFile(f.Id)))
            {
                var path = Path.Combine(series.Path, extraFile.RelativePath);
                var parkedPath = Path.ChangeExtension(path, ".swap" + Path.GetExtension(path));

                try
                {
                    _diskProvider.MoveFile(path, parkedPath);
                    extraFile.RelativePath = series.Path.GetRelativePath(parkedPath);
                    parked.Add(extraFile);
                }
                catch (Exception ex)
                {
                    _logger.Warn(ex, "Unable to move extra file aside: {0}", path);
                }
            }

            extraFileService.Upsert(parked);
        }
    }
}
