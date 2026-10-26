using NzbDrone.Core.Configuration;
using Ocularr.Http;

namespace Ocularr.Api.V1.Settings;

[V1ApiController("settings/downloadclient")]
public class DownloadClientSettingsController : SettingsController<DownloadClientSettingsResource>
{
    public DownloadClientSettingsController(IConfigFileProvider configFileProvider, IConfigService configService)
        : base(configFileProvider, configService)
    {
    }

    protected override DownloadClientSettingsResource ToResource(IConfigFileProvider configFile, IConfigService model)
    {
        return DownloadClientSettingsResourceMapper.ToResource(model);
    }
}
