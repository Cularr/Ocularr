using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace NzbDrone.Core.Test.MediaFiles
{
    internal static class MediaFixtureCatalog
    {
        public static List<MediaFixtureCase> Load()
        {
            using var stream = typeof(MediaFixtureCatalog).Assembly.GetManifestResourceStream("NzbDrone.Core.Test.MediaFiles.MediaFileExpectations.json")
                ?? throw new FileNotFoundException("Embedded media test expectations are missing.");
            return JsonSerializer.Deserialize<List<MediaFixtureCase>>(stream);
        }
    }
}
