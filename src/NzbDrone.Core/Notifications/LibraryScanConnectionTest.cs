using System;
using System.Collections.Generic;
using System.Net;
using FluentValidation.Results;
using NLog;
using NzbDrone.Common.Http;
using NzbDrone.Core.Localization;

namespace NzbDrone.Core.Notifications
{
    public static class LibraryScanConnectionTest
    {
        public static ValidationFailure TestConnection<TSettings>(this LibraryScanSettingsBase<TSettings> settings, string serviceName, Action test, ILocalizationService localizationService, Logger logger, string forbiddenKey = null)
            where TSettings : LibraryScanSettingsBase<TSettings>
        {
            try
            {
                logger.Debug("Testing connection to {0}: {1}", serviceName, settings.Address);
                test();
            }
            catch (HttpException ex) when (forbiddenKey != null && ex.Response.StatusCode == HttpStatusCode.Forbidden)
            {
                return new ValidationFailure("ApiKey", localizationService.GetLocalizedString(forbiddenKey));
            }
            catch (HttpException ex) when (ex.Response.StatusCode == HttpStatusCode.Unauthorized)
            {
                return new ValidationFailure("ApiKey", localizationService.GetLocalizedString("NotificationsValidationInvalidApiKey"));
            }
            catch (Exception ex)
            {
                logger.Error(ex, "Unable to connect to {0}", serviceName);
                return new ValidationFailure("Host", localizationService.GetLocalizedString("NotificationsValidationUnableToSendTestMessage", new Dictionary<string, object> { { "exceptionMessage", ex.Message } }));
            }

            return null;
        }
    }
}
