using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;

namespace NzbDrone.Common.Composition
{
    public class PluginLoadContext : AssemblyLoadContext
    {
        private AssemblyDependencyResolver _resolver;

        public string PluginPath { get; }

        public PluginLoadContext(string pluginPath)
            : base(isCollectible: true)
        {
            _resolver = new AssemblyDependencyResolver(pluginPath);
            PluginPath = pluginPath;
        }

        protected override Assembly Load(AssemblyName assemblyName)
        {
            var assemblyPath = _resolver.ResolveAssemblyToPath(assemblyName);

            if (assemblyPath != null)
            {
                using var fs = new FileStream(assemblyPath, FileMode.Open, FileAccess.Read);
                return LoadFromStream(fs);
            }

            var hostAssembly = GetHostAssembly(assemblyName);

            if (hostAssembly == null || IsSameMajorVersion(assemblyName, hostAssembly.GetName()))
            {
                return hostAssembly;
            }

            if (FindIncompatibility(assemblyName) is { } problem)
            {
                throw new FileLoadException(problem, assemblyName.FullName);
            }

            return null;
        }

        public static string FindIncompatibility(AssemblyName reference)
        {
            var host = GetHostAssembly(reference)?.GetName();

            if (host == null || IsSameMajorVersion(reference, host) || !reference.Name.StartsWith("Ocularr.", StringComparison.Ordinal))
            {
                return null;
            }

            return $"Plugin was built for {reference.Name} {reference.Version.Major}.x, recompile it against {host.Version.Major}.x";
        }

        private static Assembly GetHostAssembly(AssemblyName assemblyName)
        {
            return Default.Assemblies.FirstOrDefault(a => a.GetName().Name == assemblyName.Name);
        }

        private static bool IsSameMajorVersion(AssemblyName reference, AssemblyName host)
        {
            return host.Version == null || reference.Version == null || reference.Version.Major == host.Version.Major;
        }

        protected override IntPtr LoadUnmanagedDll(string unmanagedDllName)
        {
            var libraryPath = _resolver.ResolveUnmanagedDllToPath(unmanagedDllName);

            if (libraryPath != null)
            {
                return LoadUnmanagedDllFromPath(libraryPath);
            }

            return IntPtr.Zero;
        }
    }
}
