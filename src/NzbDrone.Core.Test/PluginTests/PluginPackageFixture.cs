using System.IO;
using System.IO.Compression;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Plugins.Sources;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.PluginTests
{
    [TestFixture]
    public class PluginPackageFixture : TestBase
    {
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

        [Test]
        public void should_extract_package()
        {
            var destination = Path.Combine(TempFolder, "out");

            PluginPackage.ExtractZip(GivenZip("Ocularr.Plugin.Sample.dll", "runtimes/linux/native.so"), destination);

            File.Exists(Path.Combine(destination, "Ocularr.Plugin.Sample.dll")).Should().BeTrue();
            File.Exists(Path.Combine(destination, "runtimes", "linux", "native.so")).Should().BeTrue();
            PluginPackage.ContainsPluginAssembly(destination).Should().BeTrue();
        }

        [TestCase("../evil.dll")]
        [TestCase("lib/../../evil.dll")]
        [TestCase("/abs.dll")]
        public void should_reject_entries_outside_destination(string entry)
        {
            var destination = Path.Combine(TempFolder, "out");

            Assert.Throws<InvalidDataException>(() => PluginPackage.ExtractZip(GivenZip(entry), destination));

            File.Exists(Path.Combine(TempFolder, "evil.dll")).Should().BeFalse();
        }

        [Test]
        public void should_reject_duplicate_entries()
        {
            Assert.Throws<InvalidDataException>(() => PluginPackage.ExtractZip(GivenZip("a.dll", "A.dll"), Path.Combine(TempFolder, "out")));
        }

        [Test]
        public void should_not_find_plugin_assembly_with_wrong_casing()
        {
            var destination = Path.Combine(TempFolder, "out");

            PluginPackage.ExtractZip(GivenZip("ocularr.plugin.Sample.dll"), destination);

            PluginPackage.ContainsPluginAssembly(destination).Should().BeFalse();
        }
    }
}
