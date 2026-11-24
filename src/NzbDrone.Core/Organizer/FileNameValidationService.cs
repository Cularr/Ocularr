using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentValidation.Results;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Organizer
{
    public interface IFilenameValidationService
    {
        ValidationFailure ValidateHierarchicalFilename(SampleResult sampleResult);
        ValidationFailure ValidateChronologicalFilename(SampleResult sampleResult);
        ValidationFailure ValidateSequentialFilename(SampleResult sampleResult);
    }

    public class FileNameValidationService : IFilenameValidationService
    {
        private const string ERROR_MESSAGE = "Produces invalid file names";

        public ValidationFailure ValidateHierarchicalFilename(SampleResult sampleResult)
        {
            var validationFailure = new ValidationFailure("HierarchicalChapterFormat", ERROR_MESSAGE);
            var parsedWorkInfo = sampleResult.FileName.Contains(Path.DirectorySeparatorChar)
                ? Parser.Parser.ParsePath(sampleResult.FileName)
                : Parser.Parser.ParseTitle(sampleResult.FileName);

            if (parsedWorkInfo == null)
            {
                return validationFailure;
            }

            if (!ValidateVolumeAndChapterNumbers(sampleResult.Works, parsedWorkInfo))
            {
                return validationFailure;
            }

            return null;
        }

        public ValidationFailure ValidateChronologicalFilename(SampleResult sampleResult)
        {
            var validationFailure = new ValidationFailure("ChronologicalChapterFormat", ERROR_MESSAGE);
            var parsedWorkInfo = sampleResult.FileName.Contains(Path.DirectorySeparatorChar)
                ? Parser.Parser.ParsePath(sampleResult.FileName)
                : Parser.Parser.ParseTitle(sampleResult.FileName);

            if (parsedWorkInfo == null)
            {
                return validationFailure;
            }

            if (parsedWorkInfo.IsChronological)
            {
                if (!parsedWorkInfo.ReleaseDate.Equals(sampleResult.Works.Single().ReleaseDate))
                {
                    return validationFailure;
                }

                return null;
            }

            if (!ValidateVolumeAndChapterNumbers(sampleResult.Works, parsedWorkInfo))
            {
                return validationFailure;
            }

            return null;
        }

        public ValidationFailure ValidateSequentialFilename(SampleResult sampleResult)
        {
            var validationFailure = new ValidationFailure("SequentialChapterFormat", ERROR_MESSAGE);
            var parsedWorkInfo = sampleResult.FileName.Contains(Path.DirectorySeparatorChar)
                ? Parser.Parser.ParsePath(sampleResult.FileName)
                : Parser.Parser.ParseTitle(sampleResult.FileName);

            if (parsedWorkInfo == null)
            {
                return validationFailure;
            }

            if (parsedWorkInfo.AbsoluteChapterNumbers.Any())
            {
                if (parsedWorkInfo.AbsoluteChapterNumbers.First() != sampleResult.Works.First().AbsoluteNumber)
                {
                    return validationFailure;
                }

                return null;
            }

            if (!ValidateVolumeAndChapterNumbers(sampleResult.Works, parsedWorkInfo))
            {
                return validationFailure;
            }

            return null;
        }

        private bool ValidateVolumeAndChapterNumbers(List<Work> chapters, ParsedWorkInfo parsedWorkInfo)
        {
            if ((chapters.First().VolumeNumber is int volumeNumber
                    ? !parsedWorkInfo.VolumeNumbers.Contains(volumeNumber)
                    : parsedWorkInfo.VolumeNumbers.Count > 0) ||
                !parsedWorkInfo.ChapterNumbers.OrderBy(e => e).SequenceEqual(chapters.Select(e => (decimal)e.Number).OrderBy(e => e)))
            {
                return false;
            }

            return true;
        }
    }
}
