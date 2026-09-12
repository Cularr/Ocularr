using System;
using System.IO;
using System.Reflection;
using System.Runtime.Loader;
using NzbDrone.Common.Composition;
using NzbDrone.Core.ThingiProvider;

namespace NzbDrone.Core.Plugins
{
    public interface IPlugin
    {
        string Name { get; }
        string Owner { get; }
        string GithubUrl { get; }
        Type ConfigContract { get; }
    }

    public abstract class Plugin : IPlugin
    {
        public virtual string Name => GetFolderKey(GetType().Assembly).Name ?? GetType().Assembly.GetName().Name;
        public virtual string Owner => GetFolderKey(GetType().Assembly).Owner;
        public virtual string GithubUrl { get; }
        public virtual Type ConfigContract => typeof(NullConfig);

        public static PluginKey GetKey(IPlugin plugin)
        {
            var key = GetFolderKey(plugin.GetType().Assembly);

            return key.Name != null ? key : new PluginKey(plugin.Owner, plugin.Name);
        }

        public static bool IsSameKey(PluginKey key, PluginKey other)
        {
            return string.Equals(key.Owner, other.Owner, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(key.Name, other.Name, StringComparison.OrdinalIgnoreCase);
        }

        private static PluginKey GetFolderKey(Assembly assembly)
        {
            if (AssemblyLoadContext.GetLoadContext(assembly) is not PluginLoadContext { PluginPath: not null } context)
            {
                return default;
            }

            var folder = Path.GetDirectoryName(context.PluginPath);

            return new PluginKey(Path.GetFileName(Path.GetDirectoryName(folder)), Path.GetFileName(folder));
        }
    }

    public abstract class Plugin<TSettings> : Plugin
        where TSettings : IProviderConfig, new()
    {
        public override Type ConfigContract => typeof(TSettings);
    }
}
