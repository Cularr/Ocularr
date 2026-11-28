using System.IO;
using Moq;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Plugins.Sources;
using NzbDrone.Test.Common.AutoMoq;

namespace NzbDrone.Core.Test.Framework
{
    public static class RealDiskMockerExtensions
    {
        public static void GivenRealDisk(this AutoMoqer mocker)
        {
            var disk = mocker.GetMock<IDiskProvider>();
            disk.Setup(d => d.FolderExists(It.IsAny<string>())).Returns<string>(Directory.Exists);
            disk.Setup(d => d.FileExists(It.IsAny<string>())).Returns<string>(File.Exists);
            disk.Setup(d => d.CreateFolder(It.IsAny<string>())).Callback<string>(p => Directory.CreateDirectory(p));
            disk.Setup(d => d.EnsureFolder(It.IsAny<string>())).Callback<string>(p => Directory.CreateDirectory(p));
            disk.Setup(d => d.DeleteFolder(It.IsAny<string>(), It.IsAny<bool>())).Callback<string, bool>(Directory.Delete);
            disk.Setup(d => d.MoveFolder(It.IsAny<string>(), It.IsAny<string>())).Callback<string, string>(Directory.Move);
            disk.Setup(d => d.GetDirectories(It.IsAny<string>())).Returns<string>(Directory.GetDirectories);
            disk.Setup(d => d.GetFiles(It.IsAny<string>(), It.IsAny<bool>())).Returns<string, bool>((p, r) => Directory.GetFiles(p, "*", r ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly));
            disk.Setup(d => d.ReadAllText(It.IsAny<string>())).Returns<string>(File.ReadAllText);
            disk.Setup(d => d.WriteAllText(It.IsAny<string>(), It.IsAny<string>())).Callback<string, string>(File.WriteAllText);
            disk.Setup(d => d.CopyFile(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>())).Callback<string, string, bool>(File.Copy);
            disk.Setup(d => d.MoveFile(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>())).Callback<string, string, bool>(File.Move);
            disk.Setup(d => d.ReplaceFile(It.IsAny<string>(), It.IsAny<string>())).Callback<string, string>((s, d) => File.Move(s, d, true));
            disk.Setup(d => d.DeleteFile(It.IsAny<string>())).Callback<string>(File.Delete);
            disk.Setup(d => d.OpenReadStream(It.IsAny<string>())).Returns<string>(File.OpenRead);
            disk.Setup(d => d.OpenWriteStream(It.IsAny<string>())).Returns<string>(p => new FileStream(p, FileMode.Create));
            disk.Setup(d => d.FileGetLastWrite(It.IsAny<string>())).Returns<string>(File.GetLastWriteTimeUtc);
            disk.Setup(d => d.GetFileSize(It.IsAny<string>())).Returns<string>(p => new FileInfo(p).Length);

            mocker.SetConstant<IPluginPackageService>(new PluginPackageService(disk.Object));
        }
    }
}
