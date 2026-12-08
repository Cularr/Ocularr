using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Disk;

namespace NzbDrone.Core.MediaFiles
{
    public interface IComicReadCache
    {
        bool TryGet<T>(string path, string part, out T value)
            where T : class;
        void Set<T>(string path, string part, T value)
            where T : class;
        string Version(string path);
    }

    public class ComicReadCache : IComicReadCache
    {
        private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

        private readonly IDiskProvider _diskProvider;
        private readonly ICached<object> _cache;

        public ComicReadCache(IDiskProvider diskProvider, ICacheManager cacheManager)
        {
            _diskProvider = diskProvider;
            _cache = cacheManager.GetCache<object>(GetType());
        }

        public bool TryGet<T>(string path, string part, out T value)
            where T : class
        {
            var key = Key(path, part);

            value = key == null ? null : _cache.Find(key) as T;

            return value != null;
        }

        public void Set<T>(string path, string part, T value)
            where T : class
        {
            var key = Key(path, part);

            if (key != null && value != null)
            {
                _cache.Set(key, value, Lifetime);
            }
        }

        public string Version(string path)
        {
            if (path == null)
            {
                return null;
            }

            if (_diskProvider.FileExists(path))
            {
                var sidecar = Path.ChangeExtension(path, ".xml");

                return sidecar != path && _diskProvider.FileExists(sidecar) ? $"{FileVersion(path)}|{FileVersion(sidecar)}" : FileVersion(path);
            }

            if (!_diskProvider.FolderExists(path))
            {
                return null;
            }

            var files = string.Join("\n", _diskProvider.GetFiles(path, true).Order(StringComparer.Ordinal).Select(f => $"{f}|{FileVersion(f)}"));

            return $"folder|{files.SHA256Hash()}";
        }

        private string FileVersion(string path)
        {
            return $"{_diskProvider.GetFileSize(path)}|{_diskProvider.FileGetLastWrite(path).Ticks}|{_diskProvider.FileGetCreationTime(path).Ticks}";
        }

        private string Key(string path, string part)
        {
            var version = Version(path);

            return version == null ? null : $"{part}|{version}|{path}";
        }
    }

    public static class ComicReadCacheExtensions
    {
        public static T GetOrRead<T>(this IComicReadCache cache, string path, string part, Func<T> read)
            where T : class
        {
            if (cache.TryGet<T>(path, part, out var value))
            {
                return value;
            }

            value = read();
            cache.Set(path, part, value);

            return value;
        }

        public static ComicMetadata ExtractMetadata(this IComicReadCache cache, IComicArchiveMetadataReader metadataReader, string path)
        {
            return cache.GetOrRead(path, "metadata", () => metadataReader.ExtractMetadata(path));
        }

        public static List<string> GetImageEntries(this IComicReadCache cache, IComicArchiveService archiveService, string path)
        {
            return cache.GetOrRead(path, "entries", () => archiveService.GetImageEntries(path));
        }
    }
}
