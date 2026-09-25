using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport
{
    public class ImportDecision
    {
        public LocalChapter LocalChapter { get; private set; }
        public IEnumerable<ImportRejection> Rejections { get; private set; }

        public bool Approved => Rejections.Empty();

        public ImportDecision(LocalChapter localChapter, params ImportRejection[] rejections)
        {
            LocalChapter = localChapter;
            Rejections = rejections.ToList();
        }
    }
}
