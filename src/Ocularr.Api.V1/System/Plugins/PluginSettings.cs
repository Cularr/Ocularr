using FluentValidation;
using FluentValidation.Results;
using NzbDrone.Core.Plugins;
using NzbDrone.Core.ThingiProvider;
using NzbDrone.Core.Validation;
using Ocularr.Api.V1.Provider;
using Ocularr.Http.ClientSchema;

namespace Ocularr.Api.V1.System.Plugins
{
    public static class PluginSettings
    {
        public static IProviderConfig Read(IPlugin plugin, List<Field> fields, IProviderConfig existing)
        {
            var settingsType = plugin.ConfigContract ?? typeof(NullConfig);

            if (settingsType == typeof(NullConfig))
            {
                return NullConfig.Instance;
            }

            var settings = (IProviderConfig)SchemaBuilder.ReadFromSchema(fields, settingsType, existing);

            PluginSettingsStore.KeepHiddenSettings(existing, settings);

            return settings;
        }

        public static void Verify(ValidationResult validationResult, SkipValidation skipValidation)
        {
            var result = validationResult as NzbDroneValidationResult ?? new NzbDroneValidationResult(validationResult.Errors);

            if (skipValidation == SkipValidation.None && (!result.IsValid || result.HasWarnings))
            {
                throw new ValidationException(result.Failures);
            }

            if (skipValidation == SkipValidation.Warnings && !result.IsValid)
            {
                throw new ValidationException(result.Errors);
            }
        }

        public static ValidationException Invalid(string property, string message)
        {
            return new ValidationException(new[] { new ValidationFailure(property, message) });
        }
    }
}
