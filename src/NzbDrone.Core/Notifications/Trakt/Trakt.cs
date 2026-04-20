using System;
using System.Collections.Generic;
using System.Net;
using FluentValidation.Results;
using NLog;
using NzbDrone.Common.Http;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Localization;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Notifications.Trakt.Resource;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.Notifications.Trakt
{
    // This is acceptable. Trakt does not include comics—it uses video instead. This will be removed in a future update, so no action is required at this time.
    public class Trakt : NotificationBase<TraktSettings>
    {
        private readonly ITraktProxy _proxy;
        private readonly INotificationRepository _notificationRepository;
        private readonly IExternalLinkService _externalLinkService;
        private readonly ILocalizationService _localizationService;
        private readonly Logger _logger;

        public Trakt(ITraktProxy proxy, INotificationRepository notificationRepository, IExternalLinkService externalLinkService, ILocalizationService localizationService, Logger logger)
        {
            _proxy = proxy;
            _notificationRepository = notificationRepository;
            _externalLinkService = externalLinkService;
            _localizationService = localizationService;
            _logger = logger;
        }

        public override string Link => "https://trakt.tv/";
        public override string Name => "Trakt";

        public override void OnDownload(DownloadMessage message)
        {
            RefreshTokenIfNecessary();
            AddChapterToCollection(Settings, message.Series, message.ChapterFile);
        }

        public override void OnImportComplete(ImportCompleteMessage message)
        {
            RefreshTokenIfNecessary();

            message.ChapterFiles.ForEach(f => AddChapterToCollection(Settings, message.Series, f));
        }

        public override void OnChapterFileDelete(ChapterDeleteMessage deleteMessage)
        {
            RefreshTokenIfNecessary();
            RemoveChapterFromCollection(Settings, deleteMessage.Series, deleteMessage.ChapterFile);
        }

        public override void OnSeriesAdd(SeriesAddMessage message)
        {
            RefreshTokenIfNecessary();
            AddSeriesToCollection(Settings, message.Series);
        }

        public override void OnSeriesDelete(SeriesDeleteMessage deleteMessage)
        {
            RefreshTokenIfNecessary();
            RemoveSeriesFromCollection(Settings, deleteMessage.Series);
        }

        public override ValidationResult Test()
        {
            var failures = new List<ValidationFailure>();

            RefreshTokenIfNecessary();

            try
            {
                _proxy.GetUserName(Settings.AccessToken);
            }
            catch (HttpException ex)
            {
                if (ex.Response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    _logger.Error(ex, "Access Token is invalid: " + ex.Message);

                    failures.Add(new ValidationFailure("Token", _localizationService.GetLocalizedString("NotificationsValidationInvalidAccessToken")));
                }
                else
                {
                    _logger.Error(ex, "Unable to send test message: " + ex.Message);

                    failures.Add(new ValidationFailure("Token", _localizationService.GetLocalizedString("NotificationsValidationUnableToSendTestMessage", new Dictionary<string, object> { { "exceptionMessage", ex.Message } })));
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Unable to send test message: " + ex.Message);

                failures.Add(new ValidationFailure("", _localizationService.GetLocalizedString("NotificationsValidationUnableToSendTestMessage", new Dictionary<string, object> { { "exceptionMessage", ex.Message } })));
            }

            return new ValidationResult(failures);
        }

        public override object RequestAction(string action, IDictionary<string, string> query)
        {
            if (action == "startOAuth")
            {
                var request = _proxy.GetOAuthRequest(query["callbackUrl"]);

                return new
                {
                    OauthUrl = request.Url.ToString()
                };
            }
            else if (action == "getOAuthToken")
            {
                return new
                {
                    accessToken = query["access_token"],
                    expires = DateTime.UtcNow.AddSeconds(int.Parse(query["expires_in"])),
                    refreshToken = query["refresh_token"],
                    authUser = _proxy.GetUserName(query["access_token"])
                };
            }

            return new { };
        }

        private void RefreshTokenIfNecessary()
        {
            if (Settings.Expires < DateTime.UtcNow.AddMinutes(5))
            {
                RefreshToken();
            }
        }

        private void RefreshToken()
        {
            _logger.Trace("Refreshing Token");

            Settings.Validate().Filter("RefreshToken").ThrowOnError();

            try
            {
                var response = _proxy.RefreshAuthToken(Settings.RefreshToken);

                if (response != null)
                {
                    var token = response;

                    Settings.AccessToken = token.AccessToken;
                    Settings.Expires = DateTime.UtcNow.AddSeconds(token.ExpiresIn);
                    Settings.RefreshToken = token.RefreshToken ?? Settings.RefreshToken;

                    if (Definition.Id > 0)
                    {
                        _notificationRepository.UpdateSettings((NotificationDefinition)Definition);
                    }
                }
            }
            catch (HttpException ex)
            {
                _logger.Warn(ex, "Error refreshing trakt access token");
            }
        }

        private void AddChapterToCollection(TraktSettings settings, Series series, ChapterFile chapterFile)
        {
            var payload = new TraktCollectShowsResource
            {
                Shows = new List<TraktCollectShow>()
            };

            var traktResolution = MapResolution(chapterFile.Quality.Quality.Tier);
            var mediaType = MapMediaType(chapterFile.Quality.Quality.Source);

            var payloadChapters = new List<TraktChapterResource>();

            foreach (var chapter in chapterFile.Chapters.Value)
            {
                payloadChapters.Add(new TraktChapterResource
                {
                    Number = chapter.ChapterNumber,
                    CollectedAt = DateTime.Now,
                    Resolution = traktResolution,
                    MediaType = mediaType
                });
            }

            var payloadVolumes = new List<TraktVolumeResource>();
            payloadVolumes.Add(new TraktVolumeResource
            {
                Number = chapterFile.VolumeNumber,
                Chapters = payloadChapters
            });

            payload.Shows.Add(new TraktCollectShow
            {
                Title = series.Title,
                Year = series.Year,
                Ids = new TraktShowIdsResource
                {
                    Baka = series.BakaId,
                    Imdb = _externalLinkService.FindBySeriesIdAndName(series.Id, "IMDb")?.ExternalId ?? string.Empty,
                },
                Volumes = payloadVolumes,
            });

            _proxy.AddToCollection(payload, settings.AccessToken);
        }

        private void RemoveChapterFromCollection(TraktSettings settings, Series series, ChapterFile chapterFile)
        {
            var payload = new TraktCollectShowsResource
            {
                Shows = new List<TraktCollectShow>()
            };

            var payloadChapters = new List<TraktChapterResource>();

            foreach (var chapter in chapterFile.Chapters.Value)
            {
                payloadChapters.Add(new TraktChapterResource
                {
                    Number = chapter.ChapterNumber
                });
            }

            var payloadVolumes = new List<TraktVolumeResource>();
            payloadVolumes.Add(new TraktVolumeResource
            {
                Number = chapterFile.VolumeNumber,
                Chapters = payloadChapters
            });

            payload.Shows.Add(new TraktCollectShow
            {
                Title = series.Title,
                Year = series.Year,
                Ids = new TraktShowIdsResource
                {
                    Baka = series.BakaId,
                    Imdb = _externalLinkService.FindBySeriesIdAndName(series.Id, "IMDb")?.ExternalId ?? string.Empty,
                },
                Volumes = payloadVolumes,
            });

            _proxy.RemoveFromCollection(payload, settings.AccessToken);
        }

        private void AddSeriesToCollection(TraktSettings settings, Series series)
        {
            var payload = new TraktCollectShowsResource
            {
                Shows = new List<TraktCollectShow>()
            };

            payload.Shows.Add(new TraktCollectShow
            {
                Title = series.Title,
                Year = series.Year,
                Ids = new TraktShowIdsResource
                {
                    Baka = series.BakaId,
                    Imdb = _externalLinkService.FindBySeriesIdAndName(series.Id, "IMDb")?.ExternalId ?? string.Empty,
                }
            });

            _proxy.AddToCollection(payload, settings.AccessToken);
        }

        private void RemoveSeriesFromCollection(TraktSettings settings, Series series)
        {
            var payload = new TraktCollectShowsResource
            {
                Shows = new List<TraktCollectShow>()
            };

            payload.Shows.Add(new TraktCollectShow
            {
                Title = series.Title,
                Year = series.Year,
                Ids = new TraktShowIdsResource
                {
                    Baka = series.BakaId,
                    Imdb = _externalLinkService.FindBySeriesIdAndName(series.Id, "IMDb")?.ExternalId ?? string.Empty,
                },
            });

            _proxy.RemoveFromCollection(payload, settings.AccessToken);
        }

        private string MapMediaType(QualitySource source)
        {
            var traktSource = source switch
            {
                QualitySource.Cam => "cam",
                QualitySource.WebRip => "digital",
                QualitySource.Digital => "digital",
                QualitySource.Retail => "bluray",
                QualitySource.Hybrid => "bluray",
                QualitySource.Scan => "dvd",
                QualitySource.Master => "bluray",
                _ => string.Empty
            };

            return traktSource;
        }

        private string MapResolution(ResolutionTier tier)
        {
            // For comics, we don't have interlaced content, so always use "p" suffix
            var traktResolution = tier switch
            {
                ResolutionTier.UHQ => "uhd_4k",
                ResolutionTier.HQ => "hd_1080p",
                ResolutionTier.MQ => "hd_720p",
                ResolutionTier.LQ => "sd_576p",
                ResolutionTier.ELQ => "sd_480p",
                _ => string.Empty
            };

            return traktResolution;
        }
    }
}
