using FluentValidation;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.Plugins;
using NzbDrone.Core.ThingiProvider;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.Test.PluginTests
{
    public class TestPluginSettingsValidator : AbstractValidator<TestPluginSettings>
    {
        public TestPluginSettingsValidator()
        {
            RuleFor(c => c.Limit).GreaterThan(0);
        }
    }

    public class TestPluginSettings : IProviderConfig
    {
        private static readonly TestPluginSettingsValidator Validator = new();

        [FieldDefinition(0, Label = "Limit")]
        public int Limit { get; set; } = 5;

        [FieldDefinition(1, Label = "Hidden", Hidden = HiddenType.Hidden)]
        public string HiddenValue { get; set; }

        public string State { get; set; }

        public NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }

    public class TestPlugin : Plugin<TestPluginSettings>
    {
        public override string Name => "Repo";
        public override string Owner => "owner";
    }
}
