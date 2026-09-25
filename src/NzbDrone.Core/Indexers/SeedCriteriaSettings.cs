using Equ;
using FluentValidation;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.Indexers
{
    public class SeedCriteriaSettingsValidator : AbstractValidator<SeedCriteriaSettings>
    {
        public SeedCriteriaSettingsValidator(double seedRatioMinimum = 0.0, int seedTimeMinimum = 0, int volumePackSeedTimeMinimum = 0)
        {
            RuleFor(c => c.SeedRatio).GreaterThan(0.0)
                .When(c => c.SeedRatio.HasValue)
                .AsWarning().WithMessage("Should be greater than zero");

            RuleFor(c => c.SeedTime).GreaterThan(0)
                .When(c => c.SeedTime.HasValue)
                .AsWarning().WithMessage("Should be greater than zero");

            RuleFor(c => c.VolumePackSeedRatio).GreaterThan(0.0)
                .When(c => c.VolumePackSeedRatio.HasValue)
                .AsWarning().WithMessage("Should be greater than zero");

            RuleFor(c => c.VolumePackSeedTime).GreaterThan(0)
                .When(c => c.VolumePackSeedTime.HasValue)
                .AsWarning().WithMessage("Should be greater than zero");

            if (seedRatioMinimum != 0.0)
            {
                RuleFor(c => c.SeedRatio).GreaterThanOrEqualTo(seedRatioMinimum)
                    .When(c => c.SeedRatio > 0.0)
                    .AsWarning()
                    .WithMessage($"Under {seedRatioMinimum} leads to H&R");

                RuleFor(c => c.VolumePackSeedRatio).GreaterThanOrEqualTo(seedRatioMinimum)
                    .When(c => c.VolumePackSeedRatio > 0.0)
                    .AsWarning()
                    .WithMessage($"Under {seedRatioMinimum} leads to H&R");
            }

            if (seedTimeMinimum != 0)
            {
                RuleFor(c => c.SeedTime).GreaterThanOrEqualTo(seedTimeMinimum)
                    .When(c => c.SeedTime > 0)
                    .AsWarning()
                    .WithMessage($"Under {seedTimeMinimum} leads to H&R");
            }

            if (volumePackSeedTimeMinimum != 0)
            {
                RuleFor(c => c.VolumePackSeedTime).GreaterThanOrEqualTo(volumePackSeedTimeMinimum)
                    .When(c => c.VolumePackSeedTime > 0)
                    .AsWarning()
                    .WithMessage($"Under {volumePackSeedTimeMinimum} leads to H&R");
            }
        }
    }

    public class SeedCriteriaSettings : PropertywiseEquatable<SeedCriteriaSettings>
    {
        [FieldDefinition(0, Type = FieldType.Number, Label = "IndexerSettingsSeedRatio", HelpText = "IndexerSettingsSeedRatioHelpText")]
        public double? SeedRatio { get; set; }

        [FieldDefinition(1, Type = FieldType.Number, Label = "IndexerSettingsSeedTime", Unit = "minutes", HelpText = "IndexerSettingsSeedTimeHelpText", Advanced = true)]
        public int? SeedTime { get; set; }

        [FieldDefinition(2, Type = FieldType.Select, Label = "IndexerSettingsVolumePackSeedGoal", SelectOptions = typeof(VolumePackSeedGoal), HelpText = "IndexerSettingsVolumePackSeedGoalHelpText", Advanced = true)]
        public int VolumePackSeedGoal { get; set; }

        [FieldDefinition(3, Type = FieldType.Number, Label = "IndexerSettingsVolumePackSeedRatio", HelpText = "IndexerSettingsVolumePackSeedRatioHelpText", Advanced = true)]
        public double? VolumePackSeedRatio { get; set; }

        [FieldDefinition(4, Type = FieldType.Number, Label = "IndexerSettingsVolumePackSeedTime", Unit = "minutes", HelpText = "IndexerSettingsVolumePackSeedTimeHelpText", Advanced = true)]
        public int? VolumePackSeedTime { get; set; }
    }
}
