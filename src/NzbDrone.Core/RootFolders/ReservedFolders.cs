using System;
using System.IO;
using System.Linq;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.RootFolders
{
    public static class ReservedFolders
    {
        public const string Ignore = ".ignore";
        public const string Unsorted = ".unsorted";

        public static bool IsReserved(string name)
        {
            return string.Equals(name, Ignore, StringComparison.OrdinalIgnoreCase) || string.Equals(name, Unsorted, StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsInside(string path, string name)
        {
            return Segments(path).Any(s => string.Equals(s, name, StringComparison.OrdinalIgnoreCase));
        }

        public static bool IsInsideReserved(string path)
        {
            return Segments(path).Any(IsReserved);
        }

        public static string ResolveUnsorted(string rootFolderPath, string relativePath)
        {
            if (rootFolderPath.IsNullOrWhiteSpace() || relativePath.IsNullOrWhiteSpace() || Path.IsPathRooted(relativePath))
            {
                return null;
            }

            var path = Path.GetFullPath(Path.Combine(rootFolderPath, relativePath));
            var segments = rootFolderPath.IsParentPath(path) ? Segments(rootFolderPath.GetRelativePath(path)) : Array.Empty<string>();

            return segments.Length > 1 && string.Equals(segments[0], Unsorted, StringComparison.OrdinalIgnoreCase) && !segments.Skip(1).Any(IsReserved) ? path : null;
        }

        private static string[] Segments(string path)
        {
            return (path ?? string.Empty).Split(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar, '\\' }, StringSplitOptions.RemoveEmptyEntries);
        }
    }
}
