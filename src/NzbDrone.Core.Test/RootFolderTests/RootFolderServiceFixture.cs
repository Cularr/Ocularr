using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.RootFolderTests
{
    [TestFixture]
    public class RootFolderServiceFixture : CoreTest<RootFolderService>
    {
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _namingConfig = NamingConfig.Default;

            Mocker.GetMock<IDiskProvider>()
                  .Setup(m => m.FolderExists(It.IsAny<string>()))
                  .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(m => m.FolderWritable(It.IsAny<string>()))
                  .Returns(true);

            Mocker.GetMock<IRootFolderRepository>()
                  .Setup(s => s.All())
                  .Returns(new List<RootFolder>());

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig())
                  .Returns(_namingConfig);
        }

        private void WithNonExistingFolder()
        {
            Mocker.GetMock<IDiskProvider>()
                .Setup(m => m.FolderExists(It.IsAny<string>()))
                .Returns(false);
        }

        [TestCase("D:\\Series Shows\\")]
        [TestCase("//server//folder")]
        public void should_be_able_to_add_root_dir(string path)
        {
            Mocker.GetMock<ISeriesRepository>()
                  .Setup(s => s.AllSeriesPaths())
                  .Returns(new Dictionary<int, string>());

            var root = new RootFolder { Path = path.AsOsAgnostic() };

            Subject.Add(root);

            Mocker.GetMock<IRootFolderRepository>().Verify(c => c.Insert(root), Times.Once());
        }

        [Test]
        public void should_throw_if_folder_being_added_doesnt_exist()
        {
            WithNonExistingFolder();

            Assert.Throws<DirectoryNotFoundException>(() => Subject.Add(new RootFolder { Path = "C:\\TEST".AsOsAgnostic() }));
        }

        [Test]
        public void should_be_able_to_remove_root_dir()
        {
            Subject.Remove(1);
            Mocker.GetMock<IRootFolderRepository>().Verify(c => c.Delete(1), Times.Once());
        }

        [TestCase("")]
        [TestCase(null)]
        [TestCase("BAD PATH")]
        public void invalid_folder_path_throws_on_add(string path)
        {
            Assert.Throws<ArgumentException>(() =>
                    Mocker.Resolve<RootFolderService>().Add(new RootFolder { Id = 0, Path = path }));
        }

        [Test]
        public void adding_duplicated_root_folder_should_throw()
        {
            Mocker.GetMock<IRootFolderRepository>().Setup(c => c.All()).Returns(new List<RootFolder> { new RootFolder { Path = "C:\\Series".AsOsAgnostic() } });

            Assert.Throws<InvalidOperationException>(() => Subject.Add(new RootFolder { Path = @"C:\Series".AsOsAgnostic() }));
        }

        [Test]
        public void should_throw_when_adding_not_writable_folder()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(m => m.FolderWritable(It.IsAny<string>()))
                  .Returns(false);

            Assert.Throws<UnauthorizedAccessException>(() => Subject.Add(new RootFolder { Path = @"C:\Series".AsOsAgnostic() }));
        }

        [Test]
        public void should_update_root_folder()
        {
            var path = @"C:\Comics".AsOsAgnostic();
            var rootFolder = new RootFolder { Id = 1, Path = @"C:\Elsewhere".AsOsAgnostic(), DefaultQualityProfileId = 2, DefaultTags = new HashSet<int> { 5 } };

            Mocker.GetMock<IRootFolderRepository>().Setup(s => s.Get(1)).Returns(new RootFolder { Id = 1, Path = path });
            Mocker.GetMock<ISeriesRepository>().Setup(s => s.AllSeriesPaths()).Returns(new Dictionary<int, string>());

            Subject.Update(rootFolder);

            Mocker.GetMock<IRootFolderRepository>().Verify(v => v.Update(It.Is<RootFolder>(r => r.Path == path && r.DefaultQualityProfileId == 2 && r.DefaultTags.Contains(5))), Times.Once());
        }

        [TestCase("$recycle.bin")]
        [TestCase("system volume information")]
        [TestCase("recycler")]
        [TestCase("lost+found")]
        [TestCase(".appledb")]
        [TestCase(".appledesktop")]
        [TestCase(".appledouble")]
        [TestCase("@eadir")]
        [TestCase(".grab")]
        [TestCase(".ignore")]
        [TestCase(".unsorted")]
        [TestCase(".Unsorted")]
        [TestCase(".IGNORE")]
        public void should_get_root_folder_with_subfolders_excluding_special_sub_folders(string subFolder)
        {
            var rootFolderPath = @"C:\Test\Series".AsOsAgnostic();
            var rootFolder = Builder<RootFolder>.CreateNew()
                                                .With(r => r.Path = rootFolderPath)
                                                .Build();

            var subFolders = new[]
                        {
                            "Series1",
                            "Series2",
                            "Series3",
                            subFolder
                        };

            var folders = subFolders.Select(f => Path.Combine(rootFolderPath, f)).ToArray();

            Mocker.GetMock<IRootFolderRepository>()
                  .Setup(s => s.Get(It.IsAny<int>()))
                  .Returns(rootFolder);

            Mocker.GetMock<ISeriesRepository>()
                  .Setup(s => s.AllSeriesPaths())
                  .Returns(new Dictionary<int, string>());

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.GetDirectories(rootFolder.Path))
                  .Returns(folders);

            var unmappedFolders = Subject.Get(rootFolder.Id, true).UnmappedFolders;

            unmappedFolders.Count.Should().BeGreaterThan(0);
            unmappedFolders.Should().NotContain(u => u.Name == subFolder);
            Mocker.GetMock<IDiskProvider>().Verify(v => v.CreateFolder(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_get_unmapped_folders_inside_letter_subfolder()
        {
            _namingConfig.SeriesFolderFormat = "{Series TitleFirstCharacter}\\{Series Title}".AsOsAgnostic();

            var rootFolderPath = @"C:\Test\Series".AsOsAgnostic();
            var rootFolder = Builder<RootFolder>.CreateNew()
                .With(r => r.Path = rootFolderPath)
                .Build();

            var subFolderPath = Path.Combine(rootFolderPath, "S");

            var subFolders = new[]
            {
                "Series1",
                "Series2",
                "Series3",
            };

            var folders = subFolders.Select(f => Path.Combine(subFolderPath, f)).ToArray();

            Mocker.GetMock<IRootFolderRepository>()
                .Setup(s => s.Get(It.IsAny<int>()))
                .Returns(rootFolder);

            Mocker.GetMock<ISeriesRepository>()
                .Setup(s => s.AllSeriesPaths())
                .Returns(new Dictionary<int, string>());

            Mocker.GetMock<IDiskProvider>()
                .Setup(s => s.GetDirectories(rootFolder.Path))
                .Returns(new[] { subFolderPath });

            Mocker.GetMock<IDiskProvider>()
                .Setup(s => s.GetDirectories(subFolderPath))
                .Returns(folders);

            var unmappedFolders = Subject.Get(rootFolder.Id, false).UnmappedFolders;

            unmappedFolders.Count.Should().Be(3);
        }

        [Test]
        public void should_not_descend_into_reserved_folders()
        {
            _namingConfig.SeriesFolderFormat = "{Series TitleFirstCharacter}\\{Series Title}".AsOsAgnostic();

            var rootFolder = new RootFolder { Id = 1, Path = @"C:\Test\Series".AsOsAgnostic() };
            var letter = Path.Combine(rootFolder.Path, "S");
            var ignored = Path.Combine(rootFolder.Path, ".ignore");

            Mocker.GetMock<IRootFolderRepository>().Setup(s => s.Get(1)).Returns(rootFolder);
            Mocker.GetMock<ISeriesRepository>().Setup(s => s.AllSeriesPaths()).Returns(new Dictionary<int, string>());
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetDirectories(rootFolder.Path)).Returns(new[] { letter, ignored });
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetDirectories(letter)).Returns(new[] { Path.Combine(letter, "Series Title") });
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetDirectories(ignored)).Returns(new[] { Path.Combine(ignored, "Series Title") });

            Subject.Get(1, false).UnmappedFolders.Should().ContainSingle().Which.Path.Should().Be(Path.Combine(letter, "Series Title"));
        }

        [Test]
        public void should_list_unsorted_items_for_single_root_folder_only()
        {
            var rootFolder = new RootFolder { Id = 1, Path = @"C:\Comics".AsOsAgnostic() };
            var items = new List<UnsortedItem> { new UnsortedItem { Name = "Series Title", GroupKey = "title:seriestitle" } };

            Mocker.GetMock<IRootFolderRepository>().Setup(s => s.Get(1)).Returns(rootFolder);
            Mocker.GetMock<IRootFolderRepository>().Setup(s => s.All()).Returns(new List<RootFolder> { rootFolder });
            Mocker.GetMock<ISeriesRepository>().Setup(s => s.AllSeriesPaths()).Returns(new Dictionary<int, string>());
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(rootFolder.Path)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetDirectories(rootFolder.Path)).Returns(new string[0]);
            Mocker.GetMock<IUnsortedFolderScanner>().Setup(s => s.GetLeftovers(rootFolder.Path)).Returns(items);
            Mocker.SetConstant(new Lazy<IUnsortedFolderScanner>(() => Mocker.GetMock<IUnsortedFolderScanner>().Object));

            Subject.Get(1, true, true).UnsortedItems.Should().BeEquivalentTo(items);
            Subject.Get(1, true);
            Subject.AllWithUnmappedFolders();

            Mocker.GetMock<IUnsortedFolderScanner>().Verify(s => s.GetLeftovers(It.IsAny<string>()), Times.Once());
        }
    }
}
