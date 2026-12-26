using System;

namespace NzbDrone.Core.ImportLists
{
    public interface IOAuthImportListSettings : IImportListSettings
    {
        string AccessToken { get; set; }
        string RefreshToken { get; set; }
        DateTime Expires { get; set; }
    }
}
