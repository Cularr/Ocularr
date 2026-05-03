using System.Collections.Generic;
using System.Text.Json;

namespace NzbDrone.Core.Test.MediaFiles
{
    internal sealed class MediaFixtureCase
    {
        public string Path { get; set; }
        public Dictionary<string, JsonElement> Expected { get; set; }
    }
}
