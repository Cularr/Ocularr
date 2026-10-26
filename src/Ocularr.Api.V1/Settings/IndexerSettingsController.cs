using FluentValidation;
using NzbDrone.Core.Configuration;
using Ocularr.Http;
using Ocularr.Http.Validation;

namespace Ocularr.Api.V1.Settings
{
    [V1ApiController("settings/indexer")]
    public class IndexerSettingsController : SettingsController<IndexerSettingsResource>
    {
        public IndexerSettingsController(IConfigFileProvider configFileProvider,
            IConfigService configService)
            : base(configFileProvider, configService)
        {
            SharedValidator.RuleFor(c => c.MinimumAge)
                           .GreaterThanOrEqualTo(0);

            SharedValidator.RuleFor(c => c.Retention)
                           .GreaterThanOrEqualTo(0);

            SharedValidator.RuleFor(c => c.RssSyncInterval)
                           .IsValidRssSyncInterval();
        }

        protected override IndexerSettingsResource ToResource(IConfigFileProvider configFile, IConfigService model)
        {
            return IndexerConfigResourceMapper.ToResource(model);
        }
    }
}
