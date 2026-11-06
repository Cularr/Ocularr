using System.IO;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Composition;
using NzbDrone.Test.Common;

namespace NzbDrone.Common.Test.CompositionTests
{
    [TestFixture]
    public class PluginActivatorFixture : TestBase
    {
        private string _root;

        [SetUp]
        public void Setup()
        {
            _root = Path.Combine(TempFolder, "plugins");
        }

        private string Folder(params string[] parts)
        {
            return Path.Combine(_root, Path.Combine(parts));
        }

        private void GivenGeneration(string folder, string version)
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "Ocularr.Plugin.Name.dll"), version);
        }

        private string[] Folders => Directory.GetDirectories(_root, "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(_root, f).Replace('\\', '/'))
            .OrderBy(f => f)
            .ToArray();

        private string ActiveVersion => File.ReadAllText(Folder("owner", "name", "Ocularr.Plugin.Name.dll"));

        private string PreviousVersion => File.ReadAllText(Folder(PluginActivator.PreviousFolder, "owner", "name", "Ocularr.Plugin.Name.dll"));

        [Test]
        public void should_activate_first_install()
        {
            GivenGeneration(Folder(PluginActivator.PendingFolder, "owner", "name"), "new");

            PluginActivator.ActivatePending(_root);

            ActiveVersion.Should().Be("new");
            Directory.Exists(Folder(PluginActivator.PendingFolder, "owner", "name")).Should().BeFalse();
            Directory.Exists(Folder(PluginActivator.PreviousFolder, "owner", "name")).Should().BeFalse();
        }

        [Test]
        public void should_remember_plugins_activated_in_this_start()
        {
            GivenGeneration(Folder(PluginActivator.PendingFolder, "owner", "name"), "new");

            PluginActivator.ActivatePending(_root);

            PluginActivator.WasActivated("other", "Name").Should().BeTrue();

            PluginActivator.ActivatePending(_root);

            PluginActivator.WasActivated("owner", "name").Should().BeFalse();
        }

        [Test]
        public void should_forget_activations_when_plugin_folder_is_locked()
        {
            GivenGeneration(Folder(PluginActivator.PendingFolder, "owner", "name"), "new");
            PluginActivator.ActivatePending(_root);

            using (new FileStream(Path.Combine(_root, PluginActivator.LockFile), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
            {
                PluginActivator.ActivatePending(_root);
            }

            PluginActivator.WasActivated("owner", "name").Should().BeFalse();
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_keep_active_version_as_previous()
        {
            GivenGeneration(Folder("owner", "name"), "old");
            GivenGeneration(Folder(PluginActivator.PreviousFolder, "owner", "name"), "older");
            GivenGeneration(Folder(PluginActivator.PendingFolder, "owner", "name"), "new");

            PluginActivator.ActivatePending(_root);

            ActiveVersion.Should().Be("new");
            PreviousVersion.Should().Be("old");
            Directory.Exists(Folder(PluginActivator.BackupFolder, "owner", "name")).Should().BeFalse();
        }

        [Test]
        public void should_finish_activation_interrupted_after_backup()
        {
            GivenGeneration(Folder(PluginActivator.BackupFolder, "owner", "name"), "old");
            GivenGeneration(Folder(PluginActivator.PreviousFolder, "owner", "name"), "older");
            GivenGeneration(Folder(PluginActivator.PendingFolder, "owner", "name"), "new");

            PluginActivator.ActivatePending(_root);

            ActiveVersion.Should().Be("new");
            PreviousVersion.Should().Be("old");
        }

        [Test]
        public void should_finish_activation_interrupted_after_promotion()
        {
            GivenGeneration(Folder("owner", "name"), "new");
            GivenGeneration(Folder(PluginActivator.BackupFolder, "owner", "name"), "old");
            GivenGeneration(Folder(PluginActivator.PreviousFolder, "owner", "name"), "older");

            PluginActivator.ActivatePending(_root);

            ActiveVersion.Should().Be("new");
            PreviousVersion.Should().Be("old");
        }

        [Test]
        public void should_finish_activation_interrupted_after_discarding_previous()
        {
            GivenGeneration(Folder("owner", "name"), "new");
            GivenGeneration(Folder(PluginActivator.BackupFolder, "owner", "name"), "old");

            PluginActivator.ActivatePending(_root);

            ActiveVersion.Should().Be("new");
            PreviousVersion.Should().Be("old");
        }

        [Test]
        public void should_remove_plugin_and_its_previous_version()
        {
            GivenGeneration(Folder("owner", "name"), "old");
            GivenGeneration(Folder(PluginActivator.PreviousFolder, "owner", "name"), "older");
            Directory.CreateDirectory(Folder(PluginActivator.PendingFolder, "owner", "name"));
            File.WriteAllText(Folder(PluginActivator.PendingFolder, "owner", "name", PluginActivator.RemoveMarker), string.Empty);

            PluginActivator.ActivatePending(_root);

            Directory.Exists(Folder("owner", "name")).Should().BeFalse();
            Directory.Exists(Folder(PluginActivator.PreviousFolder, "owner", "name")).Should().BeFalse();
            Directory.Exists(Folder(PluginActivator.PendingFolder, "owner", "name")).Should().BeFalse();
        }

        [Test]
        public void should_leave_no_empty_folders_after_first_install()
        {
            GivenGeneration(Folder(PluginActivator.PendingFolder, "owner", "name"), "new");

            PluginActivator.ActivatePending(_root);

            Folders.Should().Equal("owner", "owner/name");
        }

        [Test]
        public void should_leave_no_empty_folders_after_removal()
        {
            GivenGeneration(Folder("owner", "name"), "old");
            GivenGeneration(Folder(PluginActivator.PreviousFolder, "owner", "name"), "older");
            Directory.CreateDirectory(Folder(PluginActivator.PendingFolder, "owner", "name"));
            File.WriteAllText(Folder(PluginActivator.PendingFolder, "owner", "name", PluginActivator.RemoveMarker), string.Empty);

            PluginActivator.ActivatePending(_root);

            Folders.Should().Equal(PluginActivator.RemovedFolder, $"{PluginActivator.RemovedFolder}/owner", $"{PluginActivator.RemovedFolder}/owner/name");
        }

        [Test]
        public void should_remove_empty_folders_left_by_earlier_changes()
        {
            GivenGeneration(Folder("owner", "name"), "old");
            Directory.CreateDirectory(Folder(PluginActivator.PendingFolder, "owner"));
            Directory.CreateDirectory(Folder(PluginActivator.BackupFolder, "other"));
            Directory.CreateDirectory(Folder("gone"));

            PluginActivator.ActivatePending(_root);

            Folders.Should().Equal("owner", "owner/name");
        }

        [Test]
        public void should_keep_owner_folder_of_remaining_plugins_after_removal()
        {
            GivenGeneration(Folder("owner", "name"), "old");
            GivenGeneration(Folder("owner", "other"), "other");
            Directory.CreateDirectory(Folder(PluginActivator.PendingFolder, "owner", "name"));
            File.WriteAllText(Folder(PluginActivator.PendingFolder, "owner", "name", PluginActivator.RemoveMarker), string.Empty);

            PluginActivator.ActivatePending(_root);

            Folders.Should().Equal(PluginActivator.RemovedFolder, $"{PluginActivator.RemovedFolder}/owner", $"{PluginActivator.RemovedFolder}/owner/name", "owner", "owner/other");
        }

        [Test]
        public void should_finish_removal_interrupted_after_marker_was_discarded()
        {
            GivenGeneration(Folder(PluginActivator.BackupFolder, "owner", "name"), "old");

            PluginActivator.ActivatePending(_root);

            Directory.Exists(Folder("owner", "name")).Should().BeFalse();
            Directory.Exists(Folder(PluginActivator.BackupFolder, "owner", "name")).Should().BeFalse();
            Directory.Exists(Folder(PluginActivator.PreviousFolder, "owner", "name")).Should().BeFalse();
        }

        [Test]
        public void should_finish_earlier_activation_before_applying_new_pending_change()
        {
            GivenGeneration(Folder("owner", "name"), "active");
            GivenGeneration(Folder(PluginActivator.BackupFolder, "owner", "name"), "backup");
            GivenGeneration(Folder(PluginActivator.PendingFolder, "owner", "name"), "new");

            PluginActivator.ActivatePending(_root);

            ActiveVersion.Should().Be("new");
            PreviousVersion.Should().Be("active");
            Directory.Exists(Folder(PluginActivator.BackupFolder, "owner", "name")).Should().BeFalse();
        }

        [Test]
        public void should_restore_replaced_pending_change()
        {
            GivenGeneration(Folder(PluginActivator.ReplacedFolder, "owner", "name"), "queued");

            PluginActivator.ActivatePending(_root);

            ActiveVersion.Should().Be("queued");
        }

        [Test]
        public void should_drop_replaced_change_once_new_one_is_published()
        {
            GivenGeneration(Folder(PluginActivator.ReplacedFolder, "owner", "name"), "queued");
            GivenGeneration(Folder(PluginActivator.PendingFolder, "owner", "name"), "newer");

            PluginActivator.ActivatePending(_root);

            ActiveVersion.Should().Be("newer");
            Directory.Exists(Folder(PluginActivator.ReplacedFolder, "owner", "name")).Should().BeFalse();
        }

        [Test]
        public void should_keep_pending_change_when_publishing_replacement_fails()
        {
            GivenGeneration(Folder(PluginActivator.PendingFolder, "owner", "name"), "queued");

            Assert.Throws<DirectoryNotFoundException>(() => PluginActivator.ReplacePending(_root, "owner", "name", Path.Combine(TempFolder, "missing")));

            File.ReadAllText(Folder(PluginActivator.PendingFolder, "owner", "name", "Ocularr.Plugin.Name.dll")).Should().Be("queued");
        }

        [Test]
        public void should_keep_unrecovered_replaced_change_when_publishing_fails()
        {
            GivenGeneration(Folder(PluginActivator.ReplacedFolder, "owner", "name"), "queued");

            Assert.Throws<DirectoryNotFoundException>(() => PluginActivator.ReplacePending(_root, "owner", "name", Path.Combine(TempFolder, "missing")));
            PluginActivator.ActivatePending(_root);

            ActiveVersion.Should().Be("queued");
        }

        [Test]
        public void should_empty_trash_and_ignore_missing_plugin_folder()
        {
            GivenGeneration(Folder(PluginActivator.TrashFolder, "leftover"), "junk");

            PluginActivator.ActivatePending(_root);
            PluginActivator.ActivatePending(Path.Combine(TempFolder, "missing"));

            Directory.Exists(Folder(PluginActivator.TrashFolder)).Should().BeFalse();
        }

        [Test]
        public void should_not_apply_changes_while_another_instance_holds_the_plugin_folder()
        {
            GivenGeneration(Folder("owner", "name"), "old");
            GivenGeneration(Folder(PluginActivator.PendingFolder, "owner", "name"), "new");

            using (new FileStream(Folder(PluginActivator.LockFile), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
            {
                PluginActivator.ActivatePending(_root);
            }

            ActiveVersion.Should().Be("old");
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_release_plugin_folder_after_applying_changes()
        {
            GivenGeneration(Folder(PluginActivator.PendingFolder, "owner", "name"), "new");

            PluginActivator.ActivatePending(_root);

            using var stream = new FileStream(Folder(PluginActivator.LockFile), FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            ActiveVersion.Should().Be("new");
        }
    }
}
