using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Threading;
using FluentValidation.Results;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Localization;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Notifications.LANraragi
{
    public interface ILANraragiService
    {
        bool Sync(LANraragiSettings settings, Series series);
        void ScanAllLibraries(LANraragiSettings settings);
        List<Series> GetComicFolderSeries(List<Series> series);
        ValidationFailure Test(LANraragiSettings settings);
    }

    public class LANraragiService : ILANraragiService
    {
        private const int IdLength = 512000;
        private const int Tries = 6;
        private const int RetryDelay = 5000;
        private const int MaxAttempts = 10;
        private const string FolderContainer = "folder";

        private readonly ILANraragiProxy _proxy;
        private readonly IMediaFileService _mediaFileService;
        private readonly IComicTagBuilder _comicTagBuilder;
        private readonly IDiskProvider _diskProvider;
        private readonly ILocalizationService _localizationService;
        private readonly Logger _logger;
        private readonly ConcurrentDictionary<string, int> _attempts = new();

        public LANraragiService(ILANraragiProxy proxy, IMediaFileService mediaFileService, IComicTagBuilder comicTagBuilder, IDiskProvider diskProvider, ILocalizationService localizationService, Logger logger)
        {
            _proxy = proxy;
            _mediaFileService = mediaFileService;
            _comicTagBuilder = comicTagBuilder;
            _diskProvider = diskProvider;
            _localizationService = localizationService;
            _logger = logger;
        }

        internal Action<int> Sleep { get; set; } = Thread.Sleep;

        public bool Sync(LANraragiSettings settings, Series series)
        {
            try
            {
                return SyncSeries(settings, series);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Unable to sync {0} with LANraragi", series.Title);

                if (IsLastAttempt(settings, series))
                {
                    _attempts.TryRemove(AttemptKey(settings, series), out _);
                    return false;
                }

                return true;
            }
        }

        private bool SyncSeries(LANraragiSettings settings, Series series)
        {
            if (settings.CleanDatabase)
            {
                _proxy.CleanDatabase(settings);
            }

            var archives = GetArchives(series, out var complete);
            var synced = new List<LANraragiArchive>();
            var hasArchives = archives.Any();
            var total = archives.Count;
            var roundsWithoutProgress = 0;

            while (archives.Any())
            {
                var missing = new List<LANraragiArchive>();

                foreach (var archive in archives)
                {
                    var metadata = _proxy.GetMetadata(settings, archive.Id);

                    if (metadata == null)
                    {
                        missing.Add(archive);
                        continue;
                    }

                    UpdateMetadata(settings, archive, metadata);
                    synced.Add(archive);
                }

                roundsWithoutProgress = missing.Count < archives.Count ? 0 : roundsWithoutProgress + 1;

                if (missing.Any() && roundsWithoutProgress >= Tries)
                {
                    missing.ForEach(a => _logger.Debug("LANraragi has not added {0} yet, skipping", a.Path));
                    break;
                }

                if (missing.Any())
                {
                    Sleep(RetryDelay);
                }

                archives = missing;
            }

            var unfinished = synced.Count < total || !complete;
            var lastAttempt = unfinished && IsLastAttempt(settings, series);

            if (settings.GroupSeries && complete && (!unfinished || lastAttempt) && (synced.Any() || !hasArchives))
            {
                GroupSeries(settings, series, synced);
            }

            if (!unfinished || lastAttempt)
            {
                _attempts.TryRemove(AttemptKey(settings, series), out _);
            }

            return unfinished && !lastAttempt;
        }

        private bool IsLastAttempt(LANraragiSettings settings, Series series)
        {
            return _attempts.AddOrUpdate(AttemptKey(settings, series), 1, (_, attempt) => attempt + 1) >= MaxAttempts;
        }

        private static string AttemptKey(LANraragiSettings settings, Series series)
        {
            return $"{settings.BaseUrl}|{series.Id}";
        }

        public void ScanAllLibraries(LANraragiSettings settings)
        {
            _proxy.Rescan(settings);

            if (settings.CleanDatabase)
            {
                _proxy.CleanDatabase(settings);
            }
        }

        public List<Series> GetComicFolderSeries(List<Series> series)
        {
            if (series.Empty())
            {
                return series;
            }

            var folderSeriesIds = _mediaFileService.GetFilesBySeriesIds(series.Select(s => s.Id).ToList())
                                                   .Where(f => FolderContainer.Equals(f.MediaInfo?.ContainerFormat, StringComparison.OrdinalIgnoreCase))
                                                   .Select(f => f.SeriesId)
                                                   .ToHashSet();

            return series.Where(s => folderSeriesIds.Contains(s.Id)).ToList();
        }

        public ValidationFailure Test(LANraragiSettings settings)
        {
            try
            {
                _logger.Debug("Testing connection to LANraragi: {0}", settings.Address);
                _proxy.Test(settings);
            }
            catch (HttpException ex) when (ex.Response.StatusCode == HttpStatusCode.Unauthorized)
            {
                return new ValidationFailure("ApiKey", _localizationService.GetLocalizedString("NotificationsValidationInvalidApiKey"));
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Unable to connect to LANraragi");
                return new ValidationFailure("Host", _localizationService.GetLocalizedString("NotificationsValidationUnableToSendTestMessage", new Dictionary<string, object> { { "exceptionMessage", ex.Message } }));
            }

            return null;
        }

        private List<LANraragiArchive> GetArchives(Series series, out bool complete)
        {
            var archives = new List<LANraragiArchive>();
            complete = true;

            foreach (var file in _mediaFileService.GetFilesBySeries(series.Id))
            {
                var path = file.RelativePath.IsNullOrWhiteSpace() ? file.Path : Path.Combine(series.Path, file.RelativePath);

                if (_diskProvider.FolderExists(path))
                {
                    _logger.Debug("LANraragi only reads archives, skipping {0}", path);
                    continue;
                }

                if (!_diskProvider.FileExists(path))
                {
                    _logger.Debug("Unable to read {0}, keeping LANraragi tankoubon of {1}", path, series.Title);
                    complete = false;
                    continue;
                }

                var tagSeries = _comicTagBuilder.GetTagSeries(file);

                if (tagSeries != null)
                {
                    archives.Add(new LANraragiArchive(ComputeId(path), path, _comicTagBuilder.BuildTag(file, tagSeries)));
                }
            }

            return archives.DistinctBy(a => a.Id).ToList();
        }

        private string ComputeId(string path)
        {
            using var stream = _diskProvider.OpenReadStream(path);
            var buffer = new byte[IdLength];
            var length = stream.ReadAtLeast(buffer, IdLength, false);

            return Convert.ToHexString(SHA1.HashData(buffer.AsSpan(0, length))).ToLowerInvariant();
        }

        private void UpdateMetadata(LANraragiSettings settings, LANraragiArchive archive, LANraragiMetadataResource metadata)
        {
            var tags = LANraragiTags.Merge(metadata.Tags, archive.Tag);
            var title = archive.Tag.Title.IsNullOrWhiteSpace() ? null : archive.Tag.Title;
            var summary = archive.Tag.Summary.IsNullOrWhiteSpace() ? null : archive.Tag.Summary;

            if (LANraragiTags.AreEqual(tags, metadata.Tags) && (title == null || title == metadata.Title) && (summary == null || summary == metadata.Summary))
            {
                _logger.Trace("LANraragi metadata of {0} is up to date", archive.Path);
                return;
            }

            _proxy.UpdateMetadata(settings, archive.Id, title, tags, summary);
        }

        private void GroupSeries(LANraragiSettings settings, Series series, List<LANraragiArchive> archives)
        {
            var ordered = archives.OrderBy(a => a.Tag.Volume ?? int.MaxValue)
                                  .ThenBy(a => GetFirstNumber(a.Tag.Number))
                                  .ThenBy(a => a.Path, StringComparer.Ordinal)
                                  .Select(a => a.Id)
                                  .ToList();

            var seriesTag = $"ocularr:{series.ForeignSeriesId}";
            var tankoubon = _proxy.GetTankoubons(settings).FirstOrDefault(t => LANraragiTags.Contains(t.Tags, seriesTag));

            if (tankoubon == null ? ordered.Empty() : tankoubon.Archives.SequenceEqual(ordered))
            {
                return;
            }

            _proxy.UpdateTankoubonArchives(settings, tankoubon?.Id ?? _proxy.CreateTankoubon(settings, series.Title, seriesTag), ordered);
        }

        private static decimal GetFirstNumber(string number)
        {
            var first = number?.Split('-')[0];

            return decimal.TryParse(first, NumberStyles.Number, CultureInfo.InvariantCulture, out var value) ? value : decimal.MaxValue;
        }

        private class LANraragiArchive
        {
            public string Id { get; }
            public string Path { get; }
            public ComicTag Tag { get; }

            public LANraragiArchive(string id, string path, ComicTag tag)
            {
                Id = id;
                Path = path;
                Tag = tag;
            }
        }
    }
}
