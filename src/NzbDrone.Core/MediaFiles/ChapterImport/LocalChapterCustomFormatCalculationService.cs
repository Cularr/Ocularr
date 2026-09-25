using System.Collections.Generic;
using System.IO;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport;

public interface ILocalChapterCustomFormatCalculationService
{
    public List<CustomFormat> ParseChapterCustomFormats(LocalChapter localChapter);
    public void UpdateChapterCustomFormats(LocalChapter localChapter);
}

public class LocalChapterCustomFormatCalculationService : ILocalChapterCustomFormatCalculationService
{
    private readonly IBuildFileNames _fileNameBuilder;
    private readonly ICustomFormatCalculationService _formatCalculator;

    public LocalChapterCustomFormatCalculationService(IBuildFileNames fileNameBuilder, ICustomFormatCalculationService formatCalculator)
    {
        _fileNameBuilder = fileNameBuilder;
        _formatCalculator = formatCalculator;
    }

    public List<CustomFormat> ParseChapterCustomFormats(LocalChapter localChapter)
    {
        var fileNameUsedForCustomFormatCalculation = _fileNameBuilder.BuildFileName(localChapter.Chapters, localChapter.Series, localChapter.ToChapterFile());
        return _formatCalculator.ParseCustomFormat(localChapter, fileNameUsedForCustomFormatCalculation);
    }

    public void UpdateChapterCustomFormats(LocalChapter localChapter)
    {
        var fileNameUsedForCustomFormatCalculation = _fileNameBuilder.BuildFileName(localChapter.Chapters, localChapter.Series, localChapter.ToChapterFile());
        localChapter.CustomFormats = _formatCalculator.ParseCustomFormat(localChapter, fileNameUsedForCustomFormatCalculation);
        localChapter.FileNameUsedForCustomFormatCalculation = fileNameUsedForCustomFormatCalculation;
        localChapter.CustomFormatScore = localChapter.Series.QualityProfile?.Value.CalculateCustomFormatScore(localChapter.CustomFormats) ?? 0;

        localChapter.OriginalFileNameCustomFormats = _formatCalculator.ParseCustomFormat(localChapter, Path.GetFileName(localChapter.Path));
        localChapter.OriginalFileNameCustomFormatScore = localChapter.Series.QualityProfile?.Value.CalculateCustomFormatScore(localChapter.OriginalFileNameCustomFormats) ?? 0;
    }
}
