using System;
using System.Collections.Generic;
using FluentValidation;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.ImportLists.Metron
{
    public class MetronSettingsValidator : AbstractValidator<MetronSettings>
    {
        public MetronSettingsValidator()
        {
            RuleFor(c => c.BaseUrl).ValidRootUrl();
            RuleFor(c => c.ApiToken).NotEmpty();

            RuleFor(c => c.ListType).Custom((listType, context) =>
            {
                if (!Enum.IsDefined(typeof(MetronListType), listType))
                {
                    context.AddFailure($"Invalid list type: {listType}");
                }
            });
        }
    }

    public class MetronSettings : ImportListSettingsBase<MetronSettings>
    {
        private static readonly MetronSettingsValidator Validator = new();

        public override string BaseUrl { get; set; } = "https://metron.cloud/api";

        [FieldDefinition(0, Label = "ImportListsMetronSettingsApiToken", Type = FieldType.Password, Privacy = PrivacyLevel.ApiKey, HelpText = "ImportListsMetronSettingsApiTokenHelpText")]
        public string ApiToken { get; set; }

        [FieldDefinition(1, Label = "ImportListsMetronSettingsListType", Type = FieldType.Select, SelectOptions = typeof(MetronListType), HelpText = "ImportListsMetronSettingsListTypeHelpText")]
        public int ListType { get; set; }

        [FieldDefinition(2, Label = "ImportListsMetronSettingsPublishers", Type = FieldType.Tag, HelpText = "ImportListsMetronSettingsPublishersHelpText")]
        public IEnumerable<string> Publishers { get; set; } = [];

        public override NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }
}
