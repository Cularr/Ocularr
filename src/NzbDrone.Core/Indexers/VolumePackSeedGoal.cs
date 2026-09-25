using NzbDrone.Core.Annotations;

namespace NzbDrone.Core.Indexers;

public enum VolumePackSeedGoal
{
    [FieldOption(Label = "IndexerSettingsVolumePackSeedGoalUseStandardGoals")]
    UseStandardSeedGoal = 0,
    [FieldOption(Label = "IndexerSettingsVolumePackSeedGoalUseVolumePackGoals")]
    UseVolumePackSeedGoal = 1
}
