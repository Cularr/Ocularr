using NzbDrone.Common.Extensions;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Plugins;
using NzbDrone.Core.Plugins.Sources;
using Ocularr.Http.ClientSchema;

namespace Ocularr.Api.V1.System.Plugins
{
    public enum PluginVersionChoice
    {
        Keep = 0,
        Latest = 1,
        Previous = 2
    }

    public static class PluginStandardFields
    {
        public const string SourceField = "pluginSource";
        public const string AutoUpdateField = "pluginAutoUpdate";
        public const string VersionField = "pluginVersion";
        public const string VersionsAction = "getVersions";

        public static List<Field> ForTemplate(List<PluginSourceDefinition> sources, int sourceId, ILocalizationService localization)
        {
            return [Source(sources, sourceId, localization)];
        }

        public static List<Field> ForPlugin(PluginUpdateStatus status, List<PluginSourceDefinition> sources, ILocalizationService localization)
        {
            var fields = new List<Field> { Source(sources, status.Source?.Id, localization) };

            if (status.Installed == null)
            {
                return fields;
            }

            fields.Add(new Field
            {
                Order = -2,
                Name = AutoUpdateField,
                Label = localization.GetLocalizedString("PluginSettingsAutoUpdate"),
                HelpText = localization.GetLocalizedString("PluginSettingsAutoUpdateHelpText"),
                Type = "checkbox",
                Value = status.Source != null && status.Definition.AutoUpdate
            });

            fields.Add(new Field
            {
                Order = -1,
                Name = VersionField,
                Label = localization.GetLocalizedString("PluginSettingsVersion"),
                HelpText = localization.GetLocalizedString("PluginSettingsVersionHelpText"),
                Type = "select",
                Value = (int)PluginVersionChoice.Keep,
                SelectOptions = GetVersionOptions(status, localization),
                SelectOptionsProviderAction = VersionsAction
            });

            return fields;
        }

        public static List<SelectOption> GetVersionOptions(PluginUpdateStatus status, ILocalizationService localization)
        {
            var options = new List<SelectOption>();
            var latest = status.Decision?.Latest?.Version;

            if (status.Pending != null)
            {
                options.Add(Option(PluginVersionChoice.Keep, "PluginVersionPending", status.Pending, localization));
            }
            else if (status.Active != null)
            {
                var isLatest = latest != null && status.Decision?.IsAvailable != true && latest == status.Active.Version;

                options.Add(Option(PluginVersionChoice.Keep, isLatest ? "PluginVersionCurrentLatest" : "PluginVersionCurrent", status.Active, localization));
            }

            if (status.Decision?.IsAvailable == true && latest != null)
            {
                options.Add(Option(PluginVersionChoice.Latest, "PluginVersionLatest", latest.ToNormalizedString(), localization));
            }

            if (status.Pending != null && status.CanRollback && status.Active != null)
            {
                options.Add(Option(PluginVersionChoice.Previous, "PluginVersionCancelUpdate", status.Active, localization));
            }
            else if (status.Pending == null && status.CanRollback && status.Previous != null)
            {
                options.Add(Option(PluginVersionChoice.Previous, "PluginVersionPrevious", status.Previous, localization));
            }

            return options;
        }

        public static int? GetSourceId(List<Field> fields)
        {
            return GetValue(fields, SourceField)?.ToString().ParseInt32();
        }

        public static bool? GetAutoUpdate(List<Field> fields)
        {
            return bool.TryParse(GetValue(fields, AutoUpdateField)?.ToString(), out var autoUpdate) ? autoUpdate : null;
        }

        public static PluginVersionChoice GetVersion(List<Field> fields, Func<List<SelectOption>> offered)
        {
            var version = (PluginVersionChoice)(GetValue(fields, VersionField)?.ToString().ParseInt32() ?? 0);

            if (version != PluginVersionChoice.Keep && offered().All(o => o.Value != (int)version))
            {
                throw PluginSettings.Invalid(VersionField, "Selected version is not available");
            }

            return version;
        }

        private static Field Source(List<PluginSourceDefinition> sources, int? sourceId, ILocalizationService localization)
        {
            return new Field
            {
                Order = -3,
                Name = SourceField,
                Label = localization.GetLocalizedString("PluginSettingsSource"),
                HelpText = localization.GetLocalizedString("PluginSettingsSourceHelpText"),
                Type = "select",
                Value = sourceId,
                SelectOptions = sources.Select((s, i) => new SelectOption { Value = s.Id, Name = s.Name, Order = i }).ToList()
            };
        }

        private static SelectOption Option(PluginVersionChoice choice, string key, InstalledPlugin installed, ILocalizationService localization)
        {
            return Option(choice, key, installed.Version?.ToNormalizedString() ?? installed.RawFileVersion, localization);
        }

        private static SelectOption Option(PluginVersionChoice choice, string key, string? version, ILocalizationService localization)
        {
            return new SelectOption
            {
                Value = (int)choice,
                Name = localization.GetLocalizedString(key, new Dictionary<string, object> { { "version", version ?? "?" } }),
                Order = (int)choice
            };
        }

        private static object? GetValue(List<Field> fields, string name)
        {
            return fields?.FirstOrDefault(f => f.Name == name)?.Value;
        }
    }
}
