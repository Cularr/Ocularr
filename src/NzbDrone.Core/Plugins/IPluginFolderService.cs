using System.Collections.Generic;

namespace NzbDrone.Core.Plugins
{
    public interface IPluginFolderService
    {
        object SyncRoot { get; }
        string PluginFolder { get; }
        string FindInstalledFolder(string owner, string name);
        PluginKey GetFolderKey(string owner, string name);
        InstalledPlugin GetActive(string owner, string name);
        InstalledPlugin GetPending(string owner, string name);
        InstalledPlugin GetInstalled(string owner, string name);
        PluginFolderState GetState(string owner, string name);
        bool IsPendingRemoval(string owner, string name);
        bool CanRollback(string owner, string name);
        bool WasActivated(string owner, string name);
        string CreateStagingFolder(string owner, string name);
        void WriteReceipt(string folder, PluginReceipt receipt);
        void CommitPending(string owner, string name, string stagingFolder);
        void QueueRemoval(string owner, string name);
        void QueueRollback(string owner, string name, string reason = null);
        void CancelPending(string owner, string name);
        void Forget(string owner, string name);
        List<PluginKey> TakeRemovedPlugins();
        void ValidateStaging(string staging, string title, string owner, string name);
        string FindFolderWithAssembly(string assemblyName, string owner, string name);
        void DeleteFolder(string folder);
    }

    public class PluginFolderState
    {
        public InstalledPlugin Active { get; set; }
        public InstalledPlugin Pending { get; set; }
        public InstalledPlugin Previous { get; set; }
        public bool PendingRemoval { get; set; }
        public bool CanRollback { get; set; }
    }
}
