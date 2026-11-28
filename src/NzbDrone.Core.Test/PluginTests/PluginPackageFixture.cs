using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Plugins;
using NzbDrone.Core.Plugins.Sources;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.PluginTests
{
    [TestFixture]
    public class PluginPackageFixture : CoreTest<PluginPackageService>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GivenRealDisk();
        }

        private string GivenZip(params string[] entries)
        {
            var path = Path.Combine(TempFolder, Path.GetRandomFileName() + ".zip");

            using var zip = ZipFile.Open(path, ZipArchiveMode.Create);

            foreach (var entry in entries)
            {
                using var writer = new StreamWriter(zip.CreateEntry(entry).Open());
                writer.Write("data");
            }

            return path;
        }

        private string GivenPluginBuiltFor(int coreMajor)
        {
            var folder = Path.Combine(TempFolder, "plugin");
            Directory.CreateDirectory(folder);

            var metadata = new MetadataBuilder();
            metadata.AddAssembly(metadata.GetOrAddString("Ocularr.Plugin.Sample"), new Version(1, 0, 0, 0), default, default, 0, AssemblyHashAlgorithm.Sha1);
            metadata.AddModule(0, metadata.GetOrAddString("Ocularr.Plugin.Sample.dll"), metadata.GetOrAddGuid(Guid.NewGuid()), default, default);
            metadata.AddTypeDefinition(default, default, metadata.GetOrAddString("<Module>"), default, MetadataTokens.FieldDefinitionHandle(1), MetadataTokens.MethodDefinitionHandle(1));
            metadata.AddAssemblyReference(metadata.GetOrAddString("Ocularr.Core"), new Version(coreMajor, 0, 0, 0), default, default, 0, default);

            var blob = new BlobBuilder();
            new ManagedPEBuilder(PEHeaderBuilder.CreateLibraryHeader(), new MetadataRootBuilder(metadata), new BlobBuilder()).Serialize(blob);
            File.WriteAllBytes(Path.Combine(folder, "Ocularr.Plugin.Sample.dll"), blob.ToArray());

            return folder;
        }

        private static int HostMajor => typeof(Plugin).Assembly.GetName().Version.Major;

        [Test]
        public void should_accept_plugin_built_for_the_same_major_version()
        {
            Subject.ValidatePluginAssemblies(GivenPluginBuiltFor(HostMajor));
        }

        [Test]
        public void should_reject_plugin_built_for_another_major_version()
        {
            var folder = GivenPluginBuiltFor(HostMajor + 1);

            Assert.Throws<InvalidDataException>(() => Subject.ValidatePluginAssemblies(folder))
                  .Message.Should().Be($"Plugin was built for Ocularr.Core {HostMajor + 1}.x, recompile it against {HostMajor}.x");
        }

        [Test]
        public void should_extract_package()
        {
            var destination = Path.Combine(TempFolder, "out");

            Subject.ExtractZip(GivenZip("Ocularr.Plugin.Sample.dll", "runtimes/linux/native.so"), destination);

            File.Exists(Path.Combine(destination, "Ocularr.Plugin.Sample.dll")).Should().BeTrue();
            File.Exists(Path.Combine(destination, "runtimes", "linux", "native.so")).Should().BeTrue();
            Subject.ContainsPluginAssembly(destination).Should().BeTrue();
        }

        [TestCase("../evil.dll")]
        [TestCase("lib/../../evil.dll")]
        [TestCase("/abs.dll")]
        public void should_reject_entries_outside_destination(string entry)
        {
            var destination = Path.Combine(TempFolder, "out");

            Assert.Throws<InvalidDataException>(() => Subject.ExtractZip(GivenZip(entry), destination));

            File.Exists(Path.Combine(TempFolder, "evil.dll")).Should().BeFalse();
        }

        [Test]
        public void should_reject_duplicate_entries()
        {
            Assert.Throws<InvalidDataException>(() => Subject.ExtractZip(GivenZip("a.dll", "A.dll"), Path.Combine(TempFolder, "out")));
        }

        [Test]
        public void should_not_find_plugin_assembly_with_wrong_casing()
        {
            var destination = Path.Combine(TempFolder, "out");

            Subject.ExtractZip(GivenZip("ocularr.plugin.Sample.dll"), destination);

            Subject.ContainsPluginAssembly(destination).Should().BeFalse();
        }
    }
}
