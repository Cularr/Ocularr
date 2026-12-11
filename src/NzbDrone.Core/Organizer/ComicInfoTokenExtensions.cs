using System;
using System.Collections.Generic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;

namespace NzbDrone.Core.Organizer
{
    internal static class ComicInfoTokenExtensions
    {
        public static void AddComicInfoTokens(this Dictionary<string, Func<TokenMatch, string>> tokenHandlers, WorkFile workFile)
        {
            if (workFile.MediaInfo == null)
            {
                tokenHandlers["{ComicInfo Container}"] = m => "Unknown";
                tokenHandlers["{ComicInfo ImageFormat}"] = m => "Unknown";
                tokenHandlers["{ComicInfo ColorProfile}"] = m => "Unknown";
                tokenHandlers["{ComicInfo Translation}"] = m => string.Empty;
                tokenHandlers["{ComicInfo Upscaled}"] = m => string.Empty;
                tokenHandlers["{ComicInfo Webtoon}"] = m => string.Empty;
                tokenHandlers["{ComicInfo C2C}"] = m => string.Empty;
                tokenHandlers["{ComicInfo Resolution}"] = m => "Unknown";
                tokenHandlers["{ComicInfo PageCount}"] = m => "Unknown";
                tokenHandlers["{ComicInfo ReadingDirection}"] = m => "Unknown";
                tokenHandlers["{ComicInfo Language}"] = m => "Unknown";
                tokenHandlers["{ComicInfo Publisher}"] = m => string.Empty;
                tokenHandlers["{ComicInfo Writers}"] = m => string.Empty;
                tokenHandlers["{ComicInfo StoryArc}"] = m => string.Empty;
                tokenHandlers["{ComicInfo ContentRating}"] = m => string.Empty;

                return;
            }

            var containerFormat = ComicInfoFormatter.FormatContainerFormat(workFile.MediaInfo);
            var imageFormat = ComicInfoFormatter.FormatImageFormat(workFile.MediaInfo);
            var colorProfile = ComicInfoFormatter.FormatColorProfile(workFile.MediaInfo);
            var translation = ComicInfoFormatter.FormatTranslationToken(workFile.MediaInfo);
            var upscaled = ComicInfoFormatter.FormatUpscaledToken(workFile.MediaInfo);
            var webtoon = ComicInfoFormatter.FormatWebtoonToken(workFile.MediaInfo);
            var coverToCover = ComicInfoFormatter.FormatCoverToCoverToken(workFile.MediaInfo);
            var resolution = ComicInfoFormatter.FormatResolution(workFile.MediaInfo);
            var readingDirection = ComicInfoFormatter.FormatReadingDirection(workFile.MediaInfo);
            var pageCount = workFile.MediaInfo.PageCount.ToString();
            var language = workFile.MediaInfo.LanguageISO ?? string.Empty;

            tokenHandlers["{ComicInfo Container}"] = m => containerFormat;
            tokenHandlers["{ComicInfo ImageFormat}"] = m => imageFormat;
            tokenHandlers["{ComicInfo ColorProfile}"] = m => colorProfile;
            tokenHandlers["{ComicInfo Translation}"] = m => translation;
            tokenHandlers["{ComicInfo Upscaled}"] = m => upscaled;
            tokenHandlers["{ComicInfo Webtoon}"] = m => webtoon;
            tokenHandlers["{ComicInfo C2C}"] = m => coverToCover;
            tokenHandlers["{ComicInfo Resolution}"] = m => resolution;
            tokenHandlers["{ComicInfo PageCount}"] = m => pageCount;
            tokenHandlers["{ComicInfo ReadingDirection}"] = m => readingDirection;
            tokenHandlers["{ComicInfo Language}"] = m => language;
            tokenHandlers["{ComicInfo Publisher}"] = m => workFile.MediaInfo.Publisher ?? string.Empty;
            tokenHandlers["{ComicInfo Writers}"] = m => workFile.MediaInfo.Writers ?? string.Empty;
            tokenHandlers["{ComicInfo StoryArc}"] = m => workFile.MediaInfo.StoryArc ?? string.Empty;
            tokenHandlers["{ComicInfo ContentRating}"] = m => workFile.MediaInfo.ContentRating ?? string.Empty;
        }
    }
}
