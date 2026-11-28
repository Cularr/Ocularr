using System;
using System.Collections.Generic;
using System.Linq;
using Moq;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common.AutoMoq;

namespace NzbDrone.Core.Test.WorkTests
{
    public static class WorkCoverageMockerExtensions
    {
        public static void GivenOwnFileCoverage(this AutoMoqer mocker)
        {
            mocker.GivenCoverage(works => WorkCoverage.Build(works, null, f => works.Where(w => w.FileState == WorkFileState.Direct && w.WorkFiles.Value.Contains(f)).ToList()));
        }

        public static void GivenCoverage(this AutoMoqer mocker, Func<List<Work>, WorkCoverage> coverage)
        {
            mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetCoverage(It.IsAny<List<Work>>()))
                  .Returns(coverage);

            mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetCoverage(It.IsAny<RemoteWork>()))
                  .Returns<RemoteWork>(r => coverage(r.Works));
        }
    }
}
