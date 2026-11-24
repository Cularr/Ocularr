using System.IO;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles
{
    public abstract class ComicArchiveFixtureBase<TSubject> : CoreTest<TSubject>
        where TSubject : class
    {
        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IComicInfoXmlWriter>(new ComicInfoXmlWriter());
            Mocker.SetConstant<IMetronInfoXmlWriter>(new MetronInfoXmlWriter());
            Mocker.SetConstant<IComicArchiveService>(Mocker.Resolve<ComicArchiveService>());

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(It.IsAny<string>()))
                  .Returns((string path) => File.Exists(path));
        }

        protected ComicArchiveMetadataReader MetadataReader => Mocker.Resolve<ComicArchiveMetadataReader>();

        protected ComicArchiveWriter Writer => Mocker.Resolve<ComicArchiveWriter>();

        protected string GivenZip(string extension, params (string Name, string Content)[] entries)
        {
            return TestArchives.CreateZip(GetTempFilePath() + extension, entries);
        }

        protected string GivenComicFolder()
        {
            var folder = Path.Combine(TempFolder, "Series c001");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "001.jpg"), "page");

            return folder;
        }

        protected void GivenRealParsers()
        {
            Mocker.SetConstant<IComicInfoXmlParser>(Mocker.Resolve<ComicInfoXmlParser>());
            Mocker.SetConstant<ICoMetXmlParser>(Mocker.Resolve<CoMetXmlParser>());
            Mocker.SetConstant<IMetronInfoXmlParser>(Mocker.Resolve<MetronInfoXmlParser>());

            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(It.IsAny<string>())).Returns<string>(Directory.Exists);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetFiles(It.IsAny<string>(), It.IsAny<bool>())).Returns<string, bool>((p, r) => Directory.GetFiles(p, "*", r ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly));
            Mocker.GetMock<IDiskProvider>().Setup(s => s.OpenReadStream(It.IsAny<string>())).Returns<string>(File.OpenRead);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.WriteAllText(It.IsAny<string>(), It.IsAny<string>())).Callback<string, string>(File.WriteAllText);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.MoveFile(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>())).Callback<string, string, bool>(File.Move);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.DeleteFile(It.IsAny<string>())).Callback<string>(File.Delete);
        }
    }
}
