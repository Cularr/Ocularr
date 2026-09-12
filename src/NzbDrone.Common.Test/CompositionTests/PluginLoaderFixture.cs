using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.Loader;
using System.Text.Json;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Composition;
using NzbDrone.Test.Common;

namespace NzbDrone.Common.Test.CompositionTests
{
    [TestFixture]
    public class PluginLoaderFixture : TestBase
    {
        private static void EmitAssembly(string path, string name, string typeName, System.Type baseType = null)
        {
            var builder = new PersistedAssemblyBuilder(new AssemblyName(name), typeof(object).Assembly);
            var module = builder.DefineDynamicModule(name);

            if (typeName != null)
            {
                var type = module.DefineType(typeName, TypeAttributes.Public | TypeAttributes.Class, baseType ?? typeof(object));
                type.DefineDefaultConstructor(MethodAttributes.Public);
                type.CreateType();
            }

            builder.Save(path);
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static string LoadLazyDependency(string path)
        {
            var context = AssemblyLoadContext.All.OfType<PluginLoadContext>().Single(c => c.PluginPath == path);

            return context.LoadFromAssemblyName(new AssemblyName("LazyDependency")).GetName().Name;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static System.Collections.Generic.List<WeakReference> LoadAndSerialize(string path)
        {
            var (plugins, refs, _) = PluginLoader.LoadPlugins(new[] { path });
            var value = Activator.CreateInstance(plugins.Single().GetTypes().Single());

            JsonSerializer.Serialize(value, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }).Should().Be("{}");

            return refs;
        }

        private static bool HasContext(string path)
        {
            return AssemblyLoadContext.All.OfType<PluginLoadContext>().Any(c => c.PluginPath == path);
        }

        private string GivenPlugin(string name)
        {
            var folder = Path.Combine(TempFolder, name);
            Directory.CreateDirectory(folder);

            var path = Path.Combine(folder, $"{name}.dll");
            EmitAssembly(path, name, $"{name}.Entry");

            return path;
        }

        private string GivenPluginBuiltAgainstMissingType()
        {
            var name = "Ocularr.Plugin.Broken";
            var folder = Path.Combine(TempFolder, name);
            Directory.CreateDirectory(folder);

            var oldDependency = Path.Combine(TempFolder, "PluginDependency.dll");
            EmitAssembly(oldDependency, "PluginDependency", "PluginDependency.Base");

            var context = new AssemblyLoadContext("old-dependency", true);
            var baseType = context.LoadFromAssemblyPath(oldDependency).GetType("PluginDependency.Base");

            var path = Path.Combine(folder, $"{name}.dll");
            EmitAssembly(path, name, $"{name}.Entry", baseType);
            context.Unload();

            EmitAssembly(Path.Combine(folder, "PluginDependency.dll"), "PluginDependency", null);

            return path;
        }

        [Test]
        public void should_load_plugin_with_resolvable_types()
        {
            var (plugins, refs, allLoaded) = PluginLoader.LoadPlugins(new[] { GivenPlugin("Ocularr.Plugin.Good") });

            plugins.Select(p => p.GetName().Name).Should().Equal("Ocularr.Plugin.Good");
            allLoaded.Should().BeTrue();

            PluginLoader.UnloadPlugins(refs);
        }

        [Test]
        public void should_skip_only_plugin_whose_types_fail_to_load()
        {
            var paths = new[] { GivenPluginBuiltAgainstMissingType(), GivenPlugin("Ocularr.Plugin.Good") };

            var (plugins, refs, allLoaded) = PluginLoader.LoadPlugins(paths);

            plugins.Select(p => p.GetName().Name).Should().Equal("Ocularr.Plugin.Good");
            refs.Should().HaveCount(1);
            allLoaded.Should().BeFalse();
            ExceptionVerification.ExpectedErrors(1);

            PluginLoader.UnloadPlugins(refs);
        }

        [Test]
        public void should_unload_only_the_failed_plugin_context()
        {
            var broken = GivenPluginBuiltAgainstMissingType();
            var paths = new[] { GivenPlugin("Ocularr.Plugin.First"), broken, GivenPlugin("Ocularr.Plugin.Last") };

            var (plugins, refs, allLoaded) = PluginLoader.LoadPlugins(paths);

            plugins.Select(p => p.GetName().Name).Should().Equal("Ocularr.Plugin.First", "Ocularr.Plugin.Last");
            refs.Should().OnlyContain(r => r.IsAlive);
            allLoaded.Should().BeFalse();
            ExceptionVerification.ExpectedErrors(1);

            for (var i = 0; HasContext(broken) && i < 10; i++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }

            HasContext(broken).Should().BeFalse();
            HasContext(paths[0]).Should().BeTrue();
            HasContext(paths[2]).Should().BeTrue();

            plugins.Clear();
            PluginLoader.UnloadPlugins(refs).Should().BeTrue();
        }

        [Test]
        public void should_keep_loaded_plugin_context_alive_for_lazy_dependencies()
        {
            var path = GivenPlugin("Ocularr.Plugin.Lazy");
            EmitAssembly(Path.Combine(Path.GetDirectoryName(path), "LazyDependency.dll"), "LazyDependency", "LazyDependency.Type");

            var (plugins, refs, _) = PluginLoader.LoadPlugins(new[] { path });

            for (var i = 0; i < 5; i++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }

            LoadLazyDependency(path).Should().Be("LazyDependency");

            plugins.Clear();
            PluginLoader.UnloadPlugins(refs).Should().BeTrue();
        }

        [Test]
        public void should_unload_plugin_whose_types_were_serialized_with_system_text_json()
        {
            var refs = LoadAndSerialize(GivenPlugin("Ocularr.Plugin.Json"));

            PluginLoader.UnloadPlugins(refs).Should().BeTrue();
        }
    }
}
