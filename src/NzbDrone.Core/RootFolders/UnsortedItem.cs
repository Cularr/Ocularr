using System.Collections.Generic;

namespace NzbDrone.Core.RootFolders
{
    public class UnsortedItem
    {
        public string Name { get; set; }
        public string Path { get; set; }
        public string RelativePath { get; set; }
        public string GroupKey { get; set; }
        public List<string> Files { get; set; } = new();
        public int FileCount { get; set; }
        public string Reason { get; set; }
    }
}
