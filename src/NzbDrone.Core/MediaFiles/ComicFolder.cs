using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles
{
    public static class ComicFolder
    {
        public const string Extension = ".cbf";

        private static readonly HashSet<string> MetadataFileNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "ComicInfo.xml",
            "MetronInfo.xml"
        };

        public static bool IsPage(string path)
        {
            return MediaFileExtensions.ImageExtensions.Contains(Path.GetExtension(path));
        }

        private static bool IsComicFile(string path)
        {
            return MediaFileExtensions.Extensions.Contains(Path.GetExtension(path));
        }

        public static bool IsContent(string path)
        {
            return IsPage(path) || IsMetadata(path);
        }

        private static bool IsMetadata(string path)
        {
            return MetadataFileNames.Contains(Path.GetFileName(path));
        }

        public static HashSet<string> FindComicFolders(string root, IEnumerable<string> files)
        {
            var fileList = files.ToList();
            var foldersWithComics = Ancestors(fileList.Where(IsComicFile));
            var foldersWithPages = Ancestors(fileList.Where(IsPage));

            var explicitFolders = fileList.Where(IsMetadata)
                                          .Select(Path.GetDirectoryName)
                                          .Where(f => f != null && !foldersWithComics.Contains(f))
                                          .Concat(Ancestors(fileList).Where(IsNamedComicFolder))
                                          .Where(f => root.IsParentPath(f) && foldersWithPages.Contains(f))
                                          .ToHashSet();

            var foldersAboveExplicit = Ancestors(explicitFolders);

            var folders = fileList.Where(IsPage)
                                  .Select(Path.GetDirectoryName)
                                  .Where(f => f != null && !f.PathEquals(root) && !foldersWithComics.Contains(f) && !foldersAboveExplicit.Contains(f))
                                  .Concat(explicitFolders)
                                  .ToHashSet();

            folders.ExceptWith(folders.Where(f => IsInComicFolder(f, folders)).ToList());

            return folders;
        }

        public static bool IsInComicFolder(string path, ISet<string> comicFolders)
        {
            for (var parent = Path.GetDirectoryName(path); parent != null; parent = Path.GetDirectoryName(parent))
            {
                if (comicFolders.Contains(parent))
                {
                    return true;
                }
            }

            return false;
        }

        public static bool IsComicFolder(this IDiskProvider diskProvider, string path)
        {
            var folder = Path.TrimEndingDirectorySeparator(path);
            var parent = Path.GetDirectoryName(folder);

            return parent != null &&
                   diskProvider.FolderExists(folder) &&
                   FindComicFolders(parent, diskProvider.GetFiles(folder, true)).Contains(folder);
        }

        private static HashSet<string> Ancestors(IEnumerable<string> paths)
        {
            var ancestors = new HashSet<string>();

            foreach (var path in paths)
            {
                var parent = Path.GetDirectoryName(path);

                while (parent != null && ancestors.Add(parent))
                {
                    parent = Path.GetDirectoryName(parent);
                }
            }

            return ancestors;
        }

        private static bool IsNamedComicFolder(string folder)
        {
            return Path.GetExtension(folder).Equals(Extension, StringComparison.OrdinalIgnoreCase);
        }

        public static List<string> GetContentFiles(this IDiskProvider diskProvider, string folder)
        {
            return diskProvider.GetFiles(folder, true).Where(IsContent).ToList();
        }

        public static List<string> GetExtraFiles(this IDiskProvider diskProvider, string folder)
        {
            return diskProvider.GetFiles(folder, true).Where(f => !IsContent(f)).ToList();
        }

        public static bool MediaExists(this IDiskProvider diskProvider, string path)
        {
            return diskProvider.FileExists(path) || diskProvider.FolderExists(path);
        }

        public static bool IsMediaPath(this IDiskProvider diskProvider, string path)
        {
            return MediaFileExtensions.Extensions.Contains(Path.GetExtension(path)) || diskProvider.FolderExists(path);
        }

        public static ParsedWorkInfo ParsePath(this IDiskProvider diskProvider, string path)
        {
            var isNamedFolder = diskProvider.FolderExists(path) && !Path.GetExtension(path).Equals(Extension, StringComparison.OrdinalIgnoreCase);

            return Parser.Parser.ParsePath(isNamedFolder ? path + Extension : path);
        }

        public static long GetMediaSize(this IDiskProvider diskProvider, string path)
        {
            return diskProvider.FolderExists(path)
                ? diskProvider.GetContentFiles(path).Sum(diskProvider.GetFileSize)
                : diskProvider.GetFileSize(path);
        }

        public static bool IsMediaLocked(this IDiskProvider diskProvider, string path)
        {
            return diskProvider.FolderExists(path)
                ? diskProvider.GetContentFiles(path).Any(diskProvider.IsFileLocked)
                : diskProvider.IsFileLocked(path);
        }
    }
}
