using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic.Events;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser;

namespace NzbDrone.Core.DataAugmentation.Scene
{
    public interface ISceneMappingService
    {
        List<string> GetSceneNames(int bakaId, List<int> volumeNumbers, List<int> sceneVolumeNumbers);
        int? FindBakaId(string sceneTitle, string releaseTitle, int sceneVolumeNumber);
        List<SceneMapping> FindByBakaId(int bakaId);
        SceneMapping FindSceneMapping(string sceneTitle, string releaseTitle, int sceneVolumeNumber);
        int? GetSceneVolumeNumber(string seriesTitle, string releaseTitle);
        void UpdateMappings(int bakaId, List<SceneMapping> mappings);
    }

    public class SceneMappingService : ISceneMappingService,
                                       IHandle<SeriesRefreshStartingEvent>,
                                       IHandle<SeriesAddedEvent>,
                                       IHandle<SeriesImportedEvent>,
                                       IExecute<UpdateSceneMappingCommand>
    {
        private readonly ISceneMappingRepository _repository;
        private readonly IEnumerable<ISceneMappingProvider> _sceneMappingProviders;
        private readonly IEventAggregator _eventAggregator;
        private readonly Logger _logger;
        private readonly ICachedDictionary<List<SceneMapping>> _getBakaIdCache;
        private readonly ICachedDictionary<List<SceneMapping>> _findByBakaIdCache;
        private bool _updatedAfterStartup;

        public SceneMappingService(ISceneMappingRepository repository,
                                   ICacheManager cacheManager,
                                   IEnumerable<ISceneMappingProvider> sceneMappingProviders,
                                   IEventAggregator eventAggregator,
                                   Logger logger)
        {
            _repository = repository;
            _sceneMappingProviders = sceneMappingProviders;
            _eventAggregator = eventAggregator;
            _logger = logger;

            _getBakaIdCache = cacheManager.GetCacheDictionary<List<SceneMapping>>(GetType(), "baka_id");
            _findByBakaIdCache = cacheManager.GetCacheDictionary<List<SceneMapping>>(GetType(), "find_baka_id");
        }

        public List<string> GetSceneNames(int bakaId, List<int> volumeNumbers, List<int> sceneVolumeNumbers)
        {
            var mappings = FindByBakaId(bakaId);

            if (mappings == null)
            {
                return new List<string>();
            }

            var names = mappings.Where(n => volumeNumbers.Contains(n.VolumeNumber ?? -1) ||
                                            sceneVolumeNumbers.Contains(n.SceneVolumeNumber ?? -1) ||
                                            ((n.VolumeNumber ?? -1) == -1 && (n.SceneVolumeNumber ?? -1) == -1 && n.TitleType != TitleType.Native))
                                .Where(n => IsEnglish(n.SearchTerm))
                                .Select(n => n.SearchTerm)
                                .Distinct(StringComparer.InvariantCultureIgnoreCase)
                                .ToList();

            return names;
        }

        public int? FindBakaId(string seriesTitle, string releaseTitle, int sceneVolumeNumber)
        {
            return FindSceneMapping(seriesTitle, releaseTitle, sceneVolumeNumber)?.BakaId;
        }

        public List<SceneMapping> FindByBakaId(int bakaId)
        {
            if (_findByBakaIdCache.Count == 0)
            {
                RefreshCache();
            }

            var mappings = _findByBakaIdCache.Find(bakaId.ToString());

            if (mappings == null)
            {
                return new List<SceneMapping>();
            }

            return mappings;
        }

        public SceneMapping FindSceneMapping(string seriesTitle, string releaseTitle, int sceneVolumeNumber)
        {
            if (seriesTitle.IsNullOrWhiteSpace())
            {
                return null;
            }

            var mappings = FindMappings(seriesTitle, releaseTitle);

            if (mappings == null)
            {
                return null;
            }

            mappings = FilterSceneMappings(mappings, sceneVolumeNumber);

            var distinctMappings = mappings.DistinctBy(v => v.BakaId).ToList();

            if (distinctMappings.Count == 0)
            {
                return null;
            }

            if (distinctMappings.Count == 1)
            {
                var mapping = distinctMappings.First();
                _logger.Debug("Found scene mapping for: {0}. BAKA ID for mapping: {1}", seriesTitle, mapping.BakaId);
                return distinctMappings.First();
            }

            throw new InvalidSceneMappingException(mappings, releaseTitle);
        }

        public int? GetSceneVolumeNumber(string seriesTitle, string releaseTitle)
        {
            return FindSceneMapping(seriesTitle, releaseTitle, -1)?.SceneVolumeNumber;
        }

        public void UpdateMappings(int bakaId, List<SceneMapping> mappings)
        {
            var providerName = "Gutter";
            var existing = _repository.GetAllByType(providerName).Where(m => m.BakaId == bakaId).ToList();
            var valid = mappings.Where(m => m.Title.IsNotNullOrWhiteSpace()).ToList();

            for (var i = 0; i < valid.Count; i++)
            {
                valid[i].BakaId = bakaId;
                valid[i].MappingId = $"gutter-{bakaId}-{i}";
                valid[i].SearchTerm ??= valid[i].Title;
                valid[i].ParseTerm = valid[i].Title.CleanSeriesTitle();
                valid[i].ProviderName = providerName;
            }

            _repository.DeleteMany(existing);
            _repository.InsertMany(valid);

            RefreshCache();

            _eventAggregator.PublishEvent(new SceneMappingsUpdatedEvent());
        }

        private void UpdateMappings()
        {
            _logger.Info("Updating Scene mappings");

            _updatedAfterStartup = true;

            foreach (var sceneMappingProvider in _sceneMappingProviders)
            {
                try
                {
                    var mappings = sceneMappingProvider.GetSceneMappings();

                    if (mappings.Any())
                    {
                        var providerType = sceneMappingProvider.GetType().Name;

                        mappings.RemoveAll(sceneMapping =>
                        {
                            if (sceneMapping.Title.IsNullOrWhiteSpace() ||
                                sceneMapping.SearchTerm.IsNullOrWhiteSpace())
                            {
                                _logger.Warn("Invalid scene mapping found for: {0}, skipping", sceneMapping.BakaId);
                                return true;
                            }

                            return false;
                        });

                        foreach (var sceneMapping in mappings)
                        {
                            sceneMapping.ParseTerm = sceneMapping.Title.CleanSeriesTitle();
                            sceneMapping.ProviderName = providerType;
                        }

                        var existing = _repository.GetAllByType(providerType);
                        var existingByMappingId = new Dictionary<string, SceneMapping>();

                        foreach (var e in existing)
                        {
                            existingByMappingId[e.MappingId ?? $"{e.Id}"] = e;
                        }

                        var toInsert = new List<SceneMapping>();
                        var toUpdate = new List<SceneMapping>();

                        foreach (var mapping in mappings)
                        {
                            if (mapping.MappingId.IsNullOrWhiteSpace())
                            {
                                _logger.Warn("Scene mapping with missing MappingId found for: {0} {1}, skipping", mapping.BakaId, mapping.Title);
                                continue;
                            }

                            if (existingByMappingId.TryGetValue(mapping.MappingId, out var existingMapping))
                            {
                                mapping.Id = existingMapping.Id;
                                toUpdate.Add(mapping);
                                existingByMappingId.Remove(mapping.MappingId);
                            }
                            else
                            {
                                toInsert.Add(mapping);
                            }
                        }

                        var toDelete = existingByMappingId.Values.ToList();

                        _repository.DeleteMany(toDelete);
                        _repository.UpdateMany(toUpdate);
                        _repository.InsertMany(toInsert);
                    }
                    else
                    {
                        _logger.Warn("Received empty list of mapping. will not update");
                    }
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "Failed to Update Scene Mappings");
                }
            }

            RefreshCache();

            _eventAggregator.PublishEvent(new SceneMappingsUpdatedEvent());
        }

        private List<SceneMapping> FindMappings(string seriesTitle, string releaseTitle)
        {
            if (_getBakaIdCache.Count == 0)
            {
                RefreshCache();
            }

            var candidates = _getBakaIdCache.Find(seriesTitle.CleanSeriesTitle());

            if (candidates == null)
            {
                return null;
            }

            candidates = FilterSceneMappings(candidates, releaseTitle);

            if (candidates.Count <= 1)
            {
                return candidates;
            }

            var exactMatch = candidates.OrderByDescending(v => v.VolumeNumber)
                                       .Where(v => v.Title == seriesTitle)
                                       .ToList();

            if (exactMatch.Any())
            {
                return exactMatch;
            }

            var closestMatch = candidates.OrderBy(v => seriesTitle.LevenshteinDistance(v.Title, 10, 1, 10))
                                         .ThenByDescending(v => v.VolumeNumber)
                                         .First();

            return candidates.Where(v => v.Title == closestMatch.Title).ToList();
        }

        private void RefreshCache()
        {
            var mappings = _repository.All().ToList();

            _getBakaIdCache.Update(mappings.GroupBy(v => v.ParseTerm).ToDictionary(v => v.Key, v => v.ToList()));
            _findByBakaIdCache.Update(mappings.GroupBy(v => v.BakaId).ToDictionary(v => v.Key.ToString(), v => v.ToList()));
        }

        private List<SceneMapping> FilterSceneMappings(List<SceneMapping> candidates, string releaseTitle)
        {
            var filteredCandidates = candidates.Where(v => v.FilterRegex.IsNotNullOrWhiteSpace()).ToList();
            var normalCandidates = candidates.Except(filteredCandidates).ToList();

            if (releaseTitle.IsNullOrWhiteSpace())
            {
                return normalCandidates;
            }

            var simpleTitle = Parser.Parser.SimplifyTitle(releaseTitle);

            filteredCandidates = filteredCandidates.Where(v => Regex.IsMatch(simpleTitle, v.FilterRegex)).ToList();

            if (filteredCandidates.Any())
            {
                return filteredCandidates;
            }

            return normalCandidates;
        }

        private List<SceneMapping> FilterSceneMappings(List<SceneMapping> candidates, int sceneVolumeNumber)
        {
            var filteredCandidates = candidates.Where(v => (v.SceneVolumeNumber ?? -1) != -1 && (v.VolumeNumber ?? -1) != -1).ToList();
            var normalCandidates = candidates.Except(filteredCandidates).ToList();

            if (sceneVolumeNumber == -1)
            {
                return normalCandidates;
            }

            if (filteredCandidates.Any())
            {
                filteredCandidates = filteredCandidates.Where(v => v.SceneVolumeNumber <= sceneVolumeNumber)
                                                       .GroupBy(v => v.Title)
                                                       .Select(d => d.OrderByDescending(v => v.SceneVolumeNumber)
                                                                     .ThenByDescending(v => v.VolumeNumber)
                                                                     .First())
                                                       .ToList();

                return filteredCandidates;
            }

            return normalCandidates;
        }

        private bool IsEnglish(string title)
        {
            return title.All(c => c <= 255);
        }

        public void Handle(SeriesRefreshStartingEvent message)
        {
            if (message.ManualTrigger && (_findByBakaIdCache.IsExpired(TimeSpan.FromMinutes(1)) || !_updatedAfterStartup))
            {
                UpdateMappings();
            }
        }

        public void Handle(SeriesAddedEvent message)
        {
            if (!_updatedAfterStartup)
            {
                UpdateMappings();
            }
        }

        public void Handle(SeriesImportedEvent message)
        {
            if (!_updatedAfterStartup)
            {
                UpdateMappings();
            }
        }

        public void Execute(UpdateSceneMappingCommand message)
        {
            UpdateMappings();
        }
    }
}
