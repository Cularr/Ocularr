using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport
{
    public class ImportDecision
    {
        public LocalWork LocalWork { get; private set; }
        public IEnumerable<ImportRejection> Rejections { get; private set; }

        public bool Approved => Rejections.Empty();

        public ImportDecision(LocalWork localWork, params ImportRejection[] rejections)
        {
            LocalWork = localWork;
            Rejections = rejections.ToList();
        }

        public ImportDecision WithRejection(ImportSpecDecision decision)
        {
            return decision.Accepted ? this : new ImportDecision(LocalWork, Rejections.Append(new ImportRejection(decision.Reason, decision.Message)).ToArray());
        }
    }
}
