using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Composition;
using NzbDrone.Common.Reflection;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.ThingiProvider;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.Test.Datastore
{
    [TestFixture]
    public class PluginTypeUnloadFixture : DbTest
    {
        private string GivenPluginWithSettings()
        {
            var name = "Ocularr.Plugin.Settings";
            var folder = Path.Combine(TempFolder, name);
            Directory.CreateDirectory(folder);

            var builder = new PersistedAssemblyBuilder(new AssemblyName(name), typeof(object).Assembly);
            var module = builder.DefineDynamicModule(name);
            var type = module.DefineType($"{name}.PluginSettings", TypeAttributes.Public | TypeAttributes.Class, typeof(object), new[] { typeof(IProviderConfig) });
            type.DefineDefaultConstructor(MethodAttributes.Public);

            var validate = type.DefineMethod(nameof(IProviderConfig.Validate), MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig | MethodAttributes.NewSlot | MethodAttributes.Final, typeof(NzbDroneValidationResult), Type.EmptyTypes);
            var il = validate.GetILGenerator();
            il.Emit(OpCodes.Ldnull);
            il.Emit(OpCodes.Ret);
            type.DefineMethodOverride(validate, typeof(IProviderConfig).GetMethod(nameof(IProviderConfig.Validate)));
            type.CreateType();

            var path = Path.Combine(folder, $"{name}.dll");
            builder.Save(path);

            return path;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private List<WeakReference> LoadPluginAndStoreSettings()
        {
            var (plugins, refs, _) = PluginLoader.LoadPlugins(new[] { GivenPluginWithSettings() });

            ReflectionExtensions.SetCurrentAssemblies(plugins);
            TableMapping.RegisterPluginTypes();

            var settingsType = plugins.Single().GetTypes().Single();
            var repository = new IndexerRepository(Mocker.Resolve<IMainDatabase>(), Mocker.Resolve<IEventAggregator>());

            var definition = repository.Insert(new IndexerDefinition
            {
                Name = "Plugin",
                Implementation = "PluginIndexer",
                ConfigContract = settingsType.Name,
                Settings = (IProviderConfig)Activator.CreateInstance(settingsType)
            });

            definition.Name = "Updated";
            repository.Update(definition);
            repository.SetFields(definition, d => d.Settings);

            return refs;
        }

        [TearDown]
        public void TearDownPluginTypes()
        {
            ReflectionExtensions.SetCurrentAssemblies(Enumerable.Empty<Assembly>());
            TableMapping.RegisterPluginTypes();
        }

        [Test]
        public void should_unload_plugin_after_its_settings_were_stored()
        {
            var refs = LoadPluginAndStoreSettings();

            ReflectionExtensions.SetCurrentAssemblies(Enumerable.Empty<Assembly>());
            TableMapping.RegisterPluginTypes();

            PluginLoader.UnloadPlugins(refs).Should().BeTrue();
        }
    }
}
