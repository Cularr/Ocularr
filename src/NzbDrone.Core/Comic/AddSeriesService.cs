using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using FluentValidation;
using FluentValidation.Results;
using NLog;
using NzbDrone.Common.EnsureThat;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser;

namespace NzbDrone.Core.Comic
{
    public interface IAddSeriesService
    {
        Series AddSeries(Series newSeries);
        List<Series> AddSeries(List<Series> newSeries, bool ignoreErrors = false);
    }

    public class AddSeriesService : IAddSeriesService
    {
        private readonly ISeriesService _seriesService;
        private readonly IProvideSeriesInfo _seriesInfo;
        private readonly IBuildFileNames _fileNameBuilder;
        private readonly IAddSeriesValidator _addSeriesValidator;
        private readonly Logger _logger;

        public AddSeriesService(ISeriesService seriesService,
                                IProvideSeriesInfo seriesInfo,
                                IBuildFileNames fileNameBuilder,
                                IAddSeriesValidator addSeriesValidator,
                                Logger logger)
        {
            _seriesService = seriesService;
            _seriesInfo = seriesInfo;
            _fileNameBuilder = fileNameBuilder;
            _addSeriesValidator = addSeriesValidator;
            _logger = logger;
        }

        public Series AddSeries(Series newSeries)
        {
            Ensure.That(newSeries, () => newSeries).IsNotNull();

            newSeries = AddGutterData(newSeries);

            if (_seriesService.FindByBakaId(newSeries.BakaId) != null)
            {
                throw new ValidationException(new List<ValidationFailure>
                                              {
                                                  new ValidationFailure("BakaId", "This series has already been added", newSeries.BakaId)
                                              });
            }

            newSeries = SetPropertiesAndValidate(newSeries);

            _logger.Info("Adding Series {0} Path: [{1}]", newSeries, newSeries.Path);
            _seriesService.AddSeries(newSeries);

            return newSeries;
        }

        public List<Series> AddSeries(List<Series> newSeries, bool ignoreErrors = false)
        {
            var added = DateTime.UtcNow;
            var seriesToAdd = new List<Series>();
            var existingSeriesBakaIds = _seriesService.AllSeriesBakaIds();

            foreach (var s in newSeries)
            {
                if (s.Path.IsNullOrWhiteSpace())
                {
                    _logger.Info("Adding Series {0} Root Folder Path: [{1}]", s, s.RootFolderPath);
                }
                else
                {
                    _logger.Info("Adding Series {0} Path: [{1}]", s, s.Path);
                }

                try
                {
                    var series = AddGutterData(s);
                    series = SetPropertiesAndValidate(series);
                    series.Added = added;
                    if (existingSeriesBakaIds.ContainsValue(series.BakaId))
                    {
                        _logger.Debug("BAKA ID {0} was not added due to validation failure: Series {1} already exists in database", s.BakaId, s);
                        continue;
                    }

                    if (seriesToAdd.Any(f => f.BakaId == series.BakaId))
                    {
                        _logger.Trace("BAKA ID {0} was already added from another import list, not adding series {1} again", s.BakaId, s);
                        continue;
                    }

                    var duplicateSlug = seriesToAdd.FirstOrDefault(f => f.TitleSlug == series.TitleSlug);
                    if (duplicateSlug != null)
                    {
                        _logger.Debug("BAKA ID {0} was not added due to validation failure: Duplicate Slug {1} used by series {2}", s.BakaId, s.TitleSlug, duplicateSlug.BakaId);
                        continue;
                    }

                    seriesToAdd.Add(series);
                }
                catch (ValidationException ex)
                {
                    if (!ignoreErrors)
                    {
                        throw;
                    }

                    _logger.Debug("Series {0} with BAKA ID {1} was not added due to validation failures. {2}", s, s.BakaId, ex.Message);
                }
            }

            return _seriesService.AddSeries(seriesToAdd);
        }

        private Series AddGutterData(Series newSeries)
        {
            SeriesInfo info;

            newSeries.Language ??= Language.English;

            try
            {
                info = _seriesInfo.GetSeriesInfo(newSeries.BakaId, newSeries.Language);
            }
            catch (SeriesNotFoundException)
            {
                _logger.Error("Series {0} with BAKA ID {1} was not found, it may have been removed from TheBAKA. Path: {2}", newSeries, newSeries.BakaId, newSeries.Path);

                throw new ValidationException(new List<ValidationFailure>
                                              {
                                                  new ValidationFailure("BakaId", $"A series with this ID was not found. Path: {newSeries.Path}", newSeries.BakaId)
                                              });
            }
            catch (HttpException ex) when (ex.Response.StatusCode == HttpStatusCode.ServiceUnavailable)
            {
                _logger.Warn("Gutter cannot load series {0} with BAKA ID {1} right now", newSeries, newSeries.BakaId);

                throw new ValidationException(new List<ValidationFailure>
                                              {
                                                  new ValidationFailure("BakaId", "Gutter cannot load this series right now, try again in a minute", newSeries.BakaId)
                                              });
            }

            var series = info.Series;
            var canonicalId = series.BakaId;

            series.ApplyChanges(newSeries);
            series.BakaId = canonicalId;

            return series;
        }

        private Series SetPropertiesAndValidate(Series newSeries)
        {
            if (string.IsNullOrWhiteSpace(newSeries.Path))
            {
                var folderName = _fileNameBuilder.GetSeriesFolder(newSeries);
                newSeries.Path = Path.Combine(newSeries.RootFolderPath, folderName);
            }

            newSeries.CleanTitle = newSeries.Title.CleanSeriesTitle();
            newSeries.SortTitle = SeriesTitleNormalizer.Normalize(newSeries.Title, newSeries.BakaId);
            newSeries.Added = DateTime.UtcNow;

            if (newSeries.AddOptions != null && newSeries.AddOptions.Monitor == MonitorTypes.None)
            {
                newSeries.Monitored = false;
            }

            var validationResult = _addSeriesValidator.Validate(newSeries);

            if (!validationResult.IsValid)
            {
                throw new ValidationException(validationResult.Errors);
            }

            return newSeries;
        }
    }
}
