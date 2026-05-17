using System.Collections.Generic;
using System.IO;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport;

public interface ILocalWorkCustomFormatCalculationService
{
    public List<CustomFormat> ParseChapterCustomFormats(LocalWork localWork);
    public void UpdateChapterCustomFormats(LocalWork localWork);
}

public class LocalWorkCustomFormatCalculationService : ILocalWorkCustomFormatCalculationService
{
    private readonly IBuildFileNames _fileNameBuilder;
    private readonly ICustomFormatCalculationService _formatCalculator;

    public LocalWorkCustomFormatCalculationService(IBuildFileNames fileNameBuilder, ICustomFormatCalculationService formatCalculator)
    {
        _fileNameBuilder = fileNameBuilder;
        _formatCalculator = formatCalculator;
    }

    public List<CustomFormat> ParseChapterCustomFormats(LocalWork localWork)
    {
        var fileNameUsedForCustomFormatCalculation = _fileNameBuilder.BuildFileName(localWork.Chapters, localWork.Series, localWork.ToChapterFile());
        return _formatCalculator.ParseCustomFormat(localWork, fileNameUsedForCustomFormatCalculation);
    }

    public void UpdateChapterCustomFormats(LocalWork localWork)
    {
        var fileNameUsedForCustomFormatCalculation = _fileNameBuilder.BuildFileName(localWork.Chapters, localWork.Series, localWork.ToChapterFile());
        localWork.CustomFormats = _formatCalculator.ParseCustomFormat(localWork, fileNameUsedForCustomFormatCalculation);
        localWork.FileNameUsedForCustomFormatCalculation = fileNameUsedForCustomFormatCalculation;
        localWork.CustomFormatScore = localWork.Series.QualityProfile?.Value.CalculateCustomFormatScore(localWork.CustomFormats) ?? 0;

        localWork.OriginalFileNameCustomFormats = _formatCalculator.ParseCustomFormat(localWork, Path.GetFileName(localWork.Path));
        localWork.OriginalFileNameCustomFormatScore = localWork.Series.QualityProfile?.Value.CalculateCustomFormatScore(localWork.OriginalFileNameCustomFormats) ?? 0;
    }
}
