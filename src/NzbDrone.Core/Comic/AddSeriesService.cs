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
using NzbDrone.Core.Validation.Paths;

namespace NzbDrone.Core.Comic
{
    public interface IAddSeriesService
    {
        Series AddSeries(Series newSeries);
        AddSeriesResult AddSeries(List<Series> newSeries, bool ignoreErrors = false);
    }

    public class AddSeriesService : IAddSeriesService
    {
        private readonly ISeriesService _seriesService;
        private readonly IProvideSeriesInfo _seriesInfo;
        private readonly IBuildFileNames _fileNameBuilder;
        private readonly IAddSeriesValidator _addSeriesValidator;
        private readonly ISeriesPathClashService _seriesPathClashService;
        private readonly Logger _logger;

        public AddSeriesService(ISeriesService seriesService,
                                IProvideSeriesInfo seriesInfo,
                                IBuildFileNames fileNameBuilder,
                                IAddSeriesValidator addSeriesValidator,
                                ISeriesPathClashService seriesPathClashService,
                                Logger logger)
        {
            _seriesService = seriesService;
            _seriesInfo = seriesInfo;
            _fileNameBuilder = fileNameBuilder;
            _addSeriesValidator = addSeriesValidator;
            _seriesPathClashService = seriesPathClashService;
            _logger = logger;
        }

        public Series AddSeries(Series newSeries)
        {
            Ensure.That(newSeries, () => newSeries).IsNotNull();

            newSeries = AddGutterData(newSeries);

            if (_seriesService.FindByForeignSeriesId(newSeries.ForeignSeriesId) != null)
            {
                throw new ValidationException(new List<ValidationFailure>
                                              {
                                                  new ValidationFailure("ForeignSeriesId", "This series has already been added", newSeries.ForeignSeriesId)
                                              });
            }

            newSeries = SetPropertiesAndValidate(newSeries);

            _logger.Info("Adding Series {0} Path: [{1}]", newSeries, newSeries.Path);
            _seriesService.AddSeries(newSeries);

            return newSeries;
        }

        public AddSeriesResult AddSeries(List<Series> newSeries, bool ignoreErrors = false)
        {
            var added = DateTime.UtcNow;
            var seriesToAdd = new List<Series>();
            var refused = new List<ValidationFailure>();
            var existingSeriesForeignSeriesIds = _seriesService.AllSeriesForeignSeriesIds();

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

                    if (existingSeriesForeignSeriesIds.ContainsValue(series.ForeignSeriesId))
                    {
                        _logger.Debug("Gutter ID {0} was not added due to validation failure: Series {1} already exists in database", s.ForeignSeriesId, s);
                        continue;
                    }

                    if (seriesToAdd.Any(f => f.ForeignSeriesId == series.ForeignSeriesId))
                    {
                        _logger.Trace("Gutter ID {0} was already added from another import list, not adding series {1} again", s.ForeignSeriesId, s);
                        continue;
                    }

                    var clash = _seriesPathClashService.FindClash(series, seriesToAdd);

                    if (clash != null)
                    {
                        throw new ValidationException(new List<ValidationFailure> { clash });
                    }

                    seriesToAdd.Add(series);
                }
                catch (ValidationException ex)
                {
                    if (!ignoreErrors)
                    {
                        throw;
                    }

                    _logger.Debug("Series {0} with Gutter ID {1} was not added due to validation failures. {2}", s, s.ForeignSeriesId, ex.Message);
                    refused.AddRange(ex.Errors);
                }
            }

            return new AddSeriesResult
            {
                Added = _seriesService.AddSeries(seriesToAdd),
                Refused = refused
            };
        }

        private Series AddGutterData(Series newSeries)
        {
            SeriesInfo info;

            newSeries.Language ??= Language.English;

            try
            {
                info = _seriesInfo.GetSeriesInfo(newSeries.ForeignSeriesId, newSeries.Language);
            }
            catch (SeriesNotFoundException)
            {
                _logger.Error("Series {0} with Gutter ID {1} was not found, it may have been removed from Gutter. Path: {2}", newSeries, newSeries.ForeignSeriesId, newSeries.Path);

                throw new ValidationException(new List<ValidationFailure>
                                              {
                                                  new ValidationFailure("ForeignSeriesId", $"A series with this ID was not found. Path: {newSeries.Path}", newSeries.ForeignSeriesId)
                                              });
            }
            catch (HttpException ex) when (ex.Response.StatusCode == HttpStatusCode.ServiceUnavailable)
            {
                _logger.Warn("Gutter cannot load series {0} with Gutter ID {1} right now", newSeries, newSeries.ForeignSeriesId);

                throw new ValidationException(new List<ValidationFailure>
                                              {
                                                  new ValidationFailure("ForeignSeriesId", "Gutter cannot load this series right now, try again in a minute", newSeries.ForeignSeriesId)
                                              });
            }

            var series = info.Series;
            var canonicalId = series.ForeignSeriesId;

            series.ApplyChanges(newSeries);
            series.ForeignSeriesId = canonicalId;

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
            newSeries.SortTitle = SeriesTitleNormalizer.Normalize(newSeries.Title, newSeries.ForeignSeriesId);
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
