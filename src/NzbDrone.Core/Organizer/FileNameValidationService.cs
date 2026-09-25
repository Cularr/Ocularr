using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentValidation.Results;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Organizer
{
    public interface IFilenameValidationService
    {
        ValidationFailure ValidateStandardFilename(SampleResult sampleResult);
        ValidationFailure ValidateDailyFilename(SampleResult sampleResult);
        ValidationFailure ValidateAnimeFilename(SampleResult sampleResult);
    }

    public class FileNameValidationService : IFilenameValidationService
    {
        private const string ERROR_MESSAGE = "Produces invalid file names";

        public ValidationFailure ValidateStandardFilename(SampleResult sampleResult)
        {
            var validationFailure = new ValidationFailure("StandardChapterFormat", ERROR_MESSAGE);
            var parsedChapterInfo = sampleResult.FileName.Contains(Path.DirectorySeparatorChar)
                ? Parser.Parser.ParsePath(sampleResult.FileName)
                : Parser.Parser.ParseTitle(sampleResult.FileName);

            if (parsedChapterInfo == null)
            {
                return validationFailure;
            }

            if (!ValidateVolumeAndChapterNumbers(sampleResult.Chapters, parsedChapterInfo))
            {
                return validationFailure;
            }

            return null;
        }

        public ValidationFailure ValidateDailyFilename(SampleResult sampleResult)
        {
            var validationFailure = new ValidationFailure("DailyChapterFormat", ERROR_MESSAGE);
            var parsedChapterInfo = sampleResult.FileName.Contains(Path.DirectorySeparatorChar)
                ? Parser.Parser.ParsePath(sampleResult.FileName)
                : Parser.Parser.ParseTitle(sampleResult.FileName);

            if (parsedChapterInfo == null)
            {
                return validationFailure;
            }

            if (parsedChapterInfo.IsDaily)
            {
                if (!parsedChapterInfo.ReleaseDate.Equals(sampleResult.Chapters.Single().ReleaseDate))
                {
                    return validationFailure;
                }

                return null;
            }

            if (!ValidateVolumeAndChapterNumbers(sampleResult.Chapters, parsedChapterInfo))
            {
                return validationFailure;
            }

            return null;
        }

        public ValidationFailure ValidateAnimeFilename(SampleResult sampleResult)
        {
            var validationFailure = new ValidationFailure("AnimeChapterFormat", ERROR_MESSAGE);
            var parsedChapterInfo = sampleResult.FileName.Contains(Path.DirectorySeparatorChar)
                ? Parser.Parser.ParsePath(sampleResult.FileName)
                : Parser.Parser.ParseTitle(sampleResult.FileName);

            if (parsedChapterInfo == null)
            {
                return validationFailure;
            }

            if (parsedChapterInfo.AbsoluteChapterNumbers.Any())
            {
                if (!parsedChapterInfo.AbsoluteChapterNumbers.First().Equals(sampleResult.Chapters.First().AbsoluteChapterNumber))
                {
                    return validationFailure;
                }

                return null;
            }

            if (!ValidateVolumeAndChapterNumbers(sampleResult.Chapters, parsedChapterInfo))
            {
                return validationFailure;
            }

            return null;
        }

        private bool ValidateVolumeAndChapterNumbers(List<Chapter> chapters, ParsedChapterInfo parsedChapterInfo)
        {
            if (parsedChapterInfo.VolumeNumber != chapters.First().VolumeNumber ||
                !parsedChapterInfo.ChapterNumbers.OrderBy(e => e).SequenceEqual(chapters.Select(e => e.ChapterNumber).OrderBy(e => e)))
            {
                return false;
            }

            return true;
        }
    }
}
