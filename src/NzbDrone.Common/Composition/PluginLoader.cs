using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading;
using NLog;
using NzbDrone.Common.Instrumentation;

namespace NzbDrone.Common.Composition
{
    public static class PluginLoader
    {
        private static readonly Logger Logger = NzbDroneLogger.GetLogger(typeof(PluginLoader));
        private static readonly List<PluginLoadContext> LoadedContexts = new();
        private static readonly TimeSpan UnloadTimeout = TimeSpan.FromSeconds(10);

        public static PluginLoadResult LoadPlugins(IEnumerable<string> pluginPaths)
        {
            var assemblies = new List<Assembly>();
            var pluginRefs = new List<WeakReference>();
            var allLoaded = true;

            foreach (var pluginPath in pluginPaths)
            {
                try
                {
                    var (plugin, pluginRef) = LoadPlugin(pluginPath);
                    pluginRefs.Add(pluginRef);
                    assemblies.Add(plugin);
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "Unable to load plugin {0}", pluginPath);
                    allLoaded = false;
                }
            }

            return new PluginLoadResult(assemblies, pluginRefs, allLoaded);
        }

        public static bool UnloadPlugins(List<WeakReference> pluginRefs)
        {
            lock (LoadedContexts)
            {
                LoadedContexts.RemoveAll(c => pluginRefs.Any(r => ReferenceEquals(r?.Target, c)));
            }

            ClearSerializerCaches();
            RequestPluginUnload(pluginRefs);
            return AwaitPluginUnload(pluginRefs);
        }

        private static void ClearSerializerCaches()
        {
            foreach (var handler in typeof(JsonSerializerOptions).Assembly.GetCustomAttributes<MetadataUpdateHandlerAttribute>())
            {
                try
                {
                    handler.HandlerType.GetMethod("ClearCache", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static, new[] { typeof(Type[]) })?.Invoke(null, new object[] { null });
                }
                catch (Exception ex)
                {
                    Logger.Debug(ex, "Unable to clear serializer caches of {0}", handler.HandlerType);
                }
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static PluginAssemblyLoad LoadPlugin(string path)
        {
            var context = new PluginLoadContext(path);
            var weakRef = new WeakReference(context, trackResurrection: true);

            // load from stream to avoid locking on Windows
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read);
            var assembly = context.LoadFromStream(fs);

            try
            {
                assembly.GetTypes();
            }
            catch
            {
                context.Unload();
                throw;
            }

            lock (LoadedContexts)
            {
                LoadedContexts.Add(context);
            }

            return new PluginAssemblyLoad(assembly, weakRef);
        }

        private static void RequestPluginUnload(List<WeakReference> pluginRefs)
        {
            foreach (var pluginRef in pluginRefs)
            {
                ((PluginLoadContext)pluginRef?.Target)?.Unload();
            }
        }

        private static bool AwaitPluginUnload(List<WeakReference> pluginRefs)
        {
            var stopwatch = Stopwatch.StartNew();

            while (pluginRefs.Any(r => r?.IsAlive == true))
            {
                if (stopwatch.Elapsed > UnloadTimeout)
                {
                    return false;
                }

                GC.Collect();
                GC.WaitForPendingFinalizers();

                if (pluginRefs.Any(r => r?.IsAlive == true))
                {
                    Thread.Sleep(100);
                }
            }

            Logger.Debug("Plugins unloaded after {0}ms", stopwatch.ElapsedMilliseconds);

            return true;
        }

        private sealed record PluginAssemblyLoad(Assembly Plugin, WeakReference PluginReference);
    }
}
