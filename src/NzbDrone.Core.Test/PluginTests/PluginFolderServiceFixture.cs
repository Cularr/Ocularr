using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using FluentAssertions;
using NuGet.Versioning;
using NUnit.Framework;
using NzbDrone.Common.Composition;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Core.Plugins;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.PluginTests
{
    [TestFixture]
    public class PluginFolderServiceFixture : CoreTest<PluginFolderService>
    {
        private string _folder;

        [SetUp]
        public void Setup()
        {
            Mocker.GivenRealDisk();
            Mocker.SetConstant<IPluginSettingsStore>(Mocker.Resolve<PluginSettingsStore>());
            Mocker.SetConstant<IPluginSourceMatcher>(Mocker.Resolve<PluginSourceMatcher>());
            Mocker.SetConstant<IPluginFolderReader>(Mocker.Resolve<PluginFolderReader>());
            var appData = Path.Combine(TempFolder, "appdata");
            _folder = Path.Combine(appData, "plugins", "Owner", "Name");
            Directory.CreateDirectory(_folder);

            Mocker.GetMock<IAppFolderInfo>().SetupGet(a => a.AppDataFolder).Returns(appData);
        }

        private string GivenStaged(string version = "1.0.0", string artifact = "a1", List<string> rejected = null)
        {
            var staging = Subject.CreateStagingFolder("owner", "name");
            Directory.CreateDirectory(staging);
            File.WriteAllText(Path.Combine(staging, "Ocularr.Plugin.Name.dll"), version);
            Subject.WriteReceipt(staging, new PluginReceipt { Version = version, ArtifactKey = artifact, Rejected = rejected ?? new List<string>() });

            return staging;
        }

        private void GivenActive(string version, string artifact)
        {
            Subject.CommitPending("owner", "name", GivenStaged(version, artifact));
            PluginActivator.ActivatePending(Subject.PluginFolder);
        }

        [Test]
        public void should_find_installed_folder_regardless_of_casing()
        {
            Subject.FindInstalledFolder("owner", "name").Should().Be(_folder);
            Subject.GetFolderKey("owner", "name").Should().Be(new PluginKey("Owner", "Name"));
            Subject.GetFolderKey("other", "Plugin").Should().Be(new PluginKey("other", "Plugin"));
        }

        [Test]
        public void should_read_informational_version_without_loading_plugin()
        {
            var source = typeof(Newtonsoft.Json.JsonConvert).Assembly;
            File.Copy(source.Location, Path.Combine(_folder, "Ocularr.Plugin.Copy.dll"));

            var informational = source.GetCustomAttribute<AssemblyInformationalVersionAttribute>().InformationalVersion;
            var installed = Subject.GetActive("owner", "name");

            installed.RawFileVersion.Should().Be(informational);
            installed.FileVersion.Should().Be(NuGetVersion.Parse(informational));
            installed.Receipt.Should().BeNull();
            installed.MatchesReceipt.Should().BeFalse();
        }

        [Test]
        public void should_find_other_folder_with_same_plugin_assembly()
        {
            File.WriteAllText(Path.Combine(_folder, "Ocularr.Plugin.Same.dll"), "dll");

            Subject.FindFolderWithAssembly("Ocularr.Plugin.Same.dll", "nuget", "Ocularr.Plugin.Same").Should().Be(_folder);
            Subject.FindFolderWithAssembly("Ocularr.Plugin.Same.dll", "owner", "name").Should().BeNull();
            Subject.FindFolderWithAssembly("Ocularr.Plugin.Other.dll", "nuget", "Other").Should().BeNull();
        }

        [Test]
        public void should_find_pending_folder_with_same_plugin_assembly()
        {
            Subject.CommitPending("owner", "name", GivenStaged());

            Subject.FindFolderWithAssembly("Ocularr.Plugin.Name.dll", "nuget", "Other").Should().NotBeNull();
        }

        [Test]
        public void should_return_null_version_for_invalid_plugin_file()
        {
            File.WriteAllText(Path.Combine(_folder, "Ocularr.Plugin.Broken.dll"), "not a dll");

            Subject.GetActive("owner", "name").FileVersion.Should().BeNull();
        }

        [Test]
        public void should_trust_receipt_only_while_files_match()
        {
            GivenActive("1.0.0", "a1");
            Subject.GetActive("owner", "name").MatchesReceipt.Should().BeTrue();

            Directory.CreateDirectory(Path.Combine(_folder, "runtimes"));
            File.WriteAllText(Path.Combine(_folder, "runtimes", "native.so"), "native");

            Subject.GetActive("owner", "name").MatchesReceipt.Should().BeFalse();
        }

        [Test]
        public void should_not_trust_receipt_after_dependency_changed()
        {
            GivenActive("1.0.0", "a1");

            File.WriteAllText(Path.Combine(_folder, "Ocularr.Plugin.Name.dll"), "replaced");

            var installed = Subject.GetActive("owner", "name");
            installed.MatchesReceipt.Should().BeFalse();
            installed.TrustedReceipt.Should().BeNull();
        }

        [Test]
        public void should_prefer_pending_install_over_active()
        {
            GivenActive("1.0.0", "a1");
            Subject.CommitPending("owner", "name", GivenStaged("2.0.0", "a2"));

            var installed = Subject.GetInstalled("owner", "name");

            installed.IsPending.Should().BeTrue();
            installed.Version.ToString().Should().Be("2.0.0");
            Subject.GetActive("owner", "name").Version.ToString().Should().Be("1.0.0");
        }

        [Test]
        public void should_replace_pending_install_with_latest_operation()
        {
            Subject.CommitPending("owner", "name", GivenStaged("2.0.0", "a2"));
            Subject.CommitPending("owner", "name", GivenStaged("3.0.0", "a3"));

            Subject.GetPending("owner", "name").Version.ToString().Should().Be("3.0.0");

            Subject.QueueRemoval("owner", "name");

            Subject.GetPending("owner", "name").Should().BeNull();
            Subject.IsPendingRemoval("owner", "name").Should().BeTrue();
            Subject.GetInstalled("owner", "name").Should().BeNull();

            Subject.CommitPending("owner", "name", GivenStaged("4.0.0", "a4"));

            Subject.IsPendingRemoval("owner", "name").Should().BeFalse();
            Subject.GetInstalled("owner", "name").Version.ToString().Should().Be("4.0.0");
        }

        [Test]
        public void should_roll_back_to_previous_and_reject_current_release()
        {
            GivenActive("1.0.0", "a1");
            GivenActive("2.0.0", "a2");

            Subject.CanRollback("owner", "name").Should().BeTrue();
            Subject.GetState("owner", "name").Previous.Version.ToString().Should().Be("1.0.0");

            Subject.QueueRollback("owner", "name");
            PluginActivator.ActivatePending(Subject.PluginFolder);

            var installed = Subject.GetActive("owner", "name");
            installed.Version.ToString().Should().Be("1.0.0");
            installed.MatchesReceipt.Should().BeTrue();
            installed.Rejected.Should().BeEquivalentTo(new[] { "a2" });
        }

        [Test]
        public void should_keep_rejected_releases_across_rollbacks()
        {
            GivenActive("1.0.0", "a1");
            Subject.CommitPending("owner", "name", GivenStaged("3.0.0", "a3", new List<string> { "a2" }));
            PluginActivator.ActivatePending(Subject.PluginFolder);

            Subject.QueueRollback("owner", "name");
            PluginActivator.ActivatePending(Subject.PluginFolder);

            Subject.GetActive("owner", "name").Rejected.Should().BeEquivalentTo(new[] { "a2", "a3" });
        }

        [Test]
        public void should_cancel_pending_install()
        {
            Subject.CommitPending("owner", "name", GivenStaged());

            Subject.CancelPending("owner", "name");

            Subject.GetPending("owner", "name").Should().BeNull();
        }

        private string Stage(string owner, string name, string version)
        {
            var staging = Subject.CreateStagingFolder(owner, name);
            Directory.CreateDirectory(staging);
            File.WriteAllText(Path.Combine(staging, $"Ocularr.Plugin.{name}.dll"), version);
            Subject.WriteReceipt(staging, new PluginReceipt { Version = version, ArtifactKey = version });

            return staging;
        }

        [Test]
        public void should_keep_committed_operation_when_replacing_it_fails()
        {
            Subject.CommitPending("owner", "name", Stage("owner", "name", "2.0.0"));

            Assert.Throws<DirectoryNotFoundException>(() => Subject.CommitPending("owner", "name", Path.Combine(TempFolder, "missing")));

            Subject.GetPending("owner", "name").Version.ToString().Should().Be("2.0.0");
        }

        [Test]
        public void should_restore_replaced_operation_after_crash_before_publishing()
        {
            Subject.CommitPending("owner", "name", Stage("owner", "name", "2.0.0"));

            var pending = Path.Combine(Subject.PluginFolder, PluginActivator.PendingFolder, "Owner", "Name");
            var replaced = Path.Combine(Subject.PluginFolder, PluginActivator.ReplacedFolder, "Owner", "Name");
            Directory.CreateDirectory(Path.GetDirectoryName(replaced));
            Directory.Move(pending, replaced);

            PluginActivator.ActivatePending(Subject.PluginFolder);

            Subject.GetActive("owner", "name").Version.ToString().Should().Be("2.0.0");
        }

        [Test]
        public void should_share_owner_casing_with_pending_plugins()
        {
            Directory.Delete(Path.Combine(Subject.PluginFolder, "Owner"), true);

            Subject.CommitPending("Owner", "One", Stage("Owner", "One", "1.0.0"));
            Subject.CommitPending("owner", "Two", Stage("owner", "Two", "1.0.0"));

            PluginActivator.ActivatePending(Subject.PluginFolder);

            Subject.GetActive("owner", "One").Should().NotBeNull();
            Subject.GetActive("owner", "Two").Should().NotBeNull();
            Directory.GetDirectories(Subject.PluginFolder).Should().ContainSingle(d => !Path.GetFileName(d).StartsWith('.'));
        }

        [Test]
        public void should_reject_running_and_pending_release_on_rollback()
        {
            GivenActive("1.0.0", "a1");
            GivenActive("2.0.0", "a2");
            Subject.CommitPending("owner", "name", GivenStaged("3.0.0", "a3"));

            Subject.QueueRollback("owner", "name");
            PluginActivator.ActivatePending(Subject.PluginFolder);

            Subject.GetActive("owner", "name").Rejected.Should().BeEquivalentTo(new[] { "a2", "a3" });
        }

        [Test]
        public void should_hash_new_generation_with_same_size_and_time()
        {
            var stamp = new System.DateTime(2026, 1, 1, 0, 0, 0, System.DateTimeKind.Utc);
            var receiptStamp = stamp;

            foreach (var content in new[] { "AAAA", "BBBB" })
            {
                var staging = Subject.CreateStagingFolder("owner", "name");
                Directory.CreateDirectory(staging);
                var file = Path.Combine(staging, "Ocularr.Plugin.Name.dll");
                File.WriteAllText(file, content);
                File.SetLastWriteTimeUtc(file, stamp);
                Subject.WriteReceipt(staging, new PluginReceipt { Version = "1.0.0" });
                receiptStamp = receiptStamp.AddSeconds(1);
                File.SetLastWriteTimeUtc(Path.Combine(staging, PluginReceipt.FileName), receiptStamp);
                Subject.CommitPending("owner", "name", staging);
                Subject.GetPending("owner", "name").MatchesReceipt.Should().BeTrue();
                PluginActivator.ActivatePending(Subject.PluginFolder);
                Subject.GetActive("owner", "name").MatchesReceipt.Should().BeTrue();
            }
        }

        [Test]
        public void should_ignore_receipt_of_unknown_schema()
        {
            GivenActive("1.0.0", "a1");
            var path = Path.Combine(_folder, PluginReceipt.FileName);
            File.WriteAllText(path, File.ReadAllText(path).Replace("\"schema\": 1", "\"schema\": 2"));

            Subject.GetActive("owner", "name").Receipt.Should().BeNull();
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_ignore_malformed_receipt()
        {
            GivenActive("1.0.0", "a1");
            File.WriteAllText(Path.Combine(_folder, PluginReceipt.FileName), "{ not json");

            Subject.GetActive("owner", "name").Receipt.Should().BeNull();
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_read_folder_state_consistently_while_commands_replace_pending()
        {
            Subject.CommitPending("owner", "name", Stage("owner", "name", "1.0.0"));
            var failures = new System.Collections.Concurrent.ConcurrentQueue<System.Exception>();
            var stop = false;

            var readers = Enumerable.Range(0, 4).Select(_ => System.Threading.Tasks.Task.Run(() =>
            {
                while (!Volatile.Read(ref stop))
                {
                    try
                    {
                        Subject.GetState("owner", "name").Pending.Should().NotBeNull();
                    }
                    catch (System.Exception ex)
                    {
                        failures.Enqueue(ex);
                    }
                }
            })).ToArray();

            for (var i = 0; i < 50; i++)
            {
                Subject.CommitPending("owner", "name", Stage("owner", "name", "2.0.0"));
            }

            Volatile.Write(ref stop, true);
            System.Threading.Tasks.Task.WaitAll(readers);

            failures.Should().BeEmpty();
        }

        [Test]
        public void should_keep_trusting_receipt_when_plugin_writes_data_files()
        {
            GivenActive("1.0.0", "a1");

            File.WriteAllText(Path.Combine(_folder, "settings.json"), "{}");
            File.WriteAllText(Path.Combine(_folder, "Thumbs.db"), "x");

            Subject.GetActive("owner", "name").MatchesReceipt.Should().BeTrue();
        }

        [Test]
        [Platform(Exclude = "Win,MacOsX")]
        public void should_find_plugin_in_any_owner_folder_casing()
        {
            Directory.CreateDirectory(Path.Combine(Subject.PluginFolder, "owner", "Other"));

            Subject.FindInstalledFolder("OWNER", "name").Should().Be(_folder);
            Subject.FindInstalledFolder("OWNER", "other").Should().Be(Path.Combine(Subject.PluginFolder, "owner", "Other"));
        }

        [Test]
        public void should_not_resurrect_replaced_install_after_cancelling()
        {
            Subject.CommitPending("owner", "name", GivenStaged("2.0.0", "a2"));
            var pending = Path.Combine(Subject.PluginFolder, PluginActivator.PendingFolder, "Owner", "Name");
            var replaced = Path.Combine(Subject.PluginFolder, PluginActivator.ReplacedFolder, "Owner", "Name");
            Directory.CreateDirectory(Path.GetDirectoryName(replaced));
            Directory.Move(pending, replaced);

            Subject.CancelPending("owner", "name");
            PluginActivator.ActivatePending(Subject.PluginFolder);

            Subject.GetActive("owner", "name")?.Version.Should().BeNull();
        }

        [Test]
        public void should_forget_previous_version_of_deleted_plugin()
        {
            GivenActive("1.0.0", "a1");
            GivenActive("2.0.0", "a2");

            Subject.Forget("owner", "name");

            Subject.CanRollback("owner", "name").Should().BeFalse();
        }

        [Test]
        public void should_refuse_rollback_to_assembly_now_used_by_another_plugin()
        {
            GivenActive("1.0.0", "a1");
            GivenActive("2.0.0", "a2");
            var other = Path.Combine(Subject.PluginFolder, "other", "Plugin");
            Directory.CreateDirectory(other);
            File.WriteAllText(Path.Combine(other, "Ocularr.Plugin.Name.dll"), "other");

            Assert.Throws<System.InvalidOperationException>(() => Subject.QueueRollback("owner", "name"));

            Subject.GetPending("owner", "name").Should().BeNull();
        }
    }
}
