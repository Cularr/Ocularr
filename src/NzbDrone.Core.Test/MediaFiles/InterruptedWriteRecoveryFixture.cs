using System;
using System.Collections.Generic;
using System.IO;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class InterruptedWriteRecoveryFixture : CoreTest<InterruptedWriteRecovery>
    {
        [TestCase(2, true)]
        [TestCase(0, false)]
        public void should_remove_only_stale_partial_files(int hoursOld, bool removed)
        {
            var folder = @"C:\Test\Series\Series".AsOsAgnostic();
            var partial = Path.Combine(folder, "c001.cbz.0123456789abcdef0123456789abcdef.partial");

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetFiles(folder, false))
                  .Returns(new[] { partial, Path.Combine(folder, "notes.partial") });

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetDirectories(folder))
                  .Returns(Array.Empty<string>());

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileGetLastWrite(partial))
                  .Returns(DateTime.UtcNow.AddHours(-hoursOld).AddMinutes(-1));

            Subject.Recover(folder, new List<string>());

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.DeleteFile(partial), removed ? Times.Once() : Times.Never());

            Mocker.GetMock<IDiskProvider>()
                  .Verify(v => v.DeleteFile(Path.Combine(folder, "notes.partial")), Times.Never());
        }
    }
}
