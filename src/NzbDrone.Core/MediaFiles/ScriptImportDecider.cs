using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Processes;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tags;

namespace NzbDrone.Core.MediaFiles
{
    public interface IImportScript
    {
        public ScriptImportDecision TryImport(string sourcePath, string destinationFilePath, LocalWork localWork, WorkFile workFile, TransferMode mode);
    }

    public class ImportScriptService : IImportScript
    {
        private readonly IConfigFileProvider _configFileProvider;
        private readonly IComicFileInfoReader _comicFileInfoReader;
        private readonly IProcessProvider _processProvider;
        private readonly IConfigService _configService;
        private readonly ISeriesExternalLinkService _seriesExternalLinkService;
        private readonly ITagRepository _tagRepository;
        private readonly IDiskProvider _diskProvider;
        private readonly Logger _logger;

        public ImportScriptService(IProcessProvider processProvider,
                                   IComicFileInfoReader comicFileInfoReader,
                                   IConfigService configService,
                                   IConfigFileProvider configFileProvider,
                                   ISeriesExternalLinkService seriesExternalLinkService,
                                   ITagRepository tagRepository,
                                   IDiskProvider diskProvider,
                                   Logger logger)
        {
            _processProvider = processProvider;
            _comicFileInfoReader = comicFileInfoReader;
            _configService = configService;
            _configFileProvider = configFileProvider;
            _seriesExternalLinkService = seriesExternalLinkService;
            _tagRepository = tagRepository;
            _diskProvider = diskProvider;
            _logger = logger;
        }

        private static readonly Regex OutputRegex = new Regex(@"^(?:\[(?:(?<mediaFile>MediaFile)|(?<extraFile>ExtraFile))\]\s?(?<fileName>.+)|(?<preventExtraImport>\[PreventExtraImport\])|\[MoveStatus\]\s?(?:(?<deferMove>DeferMove)|(?<moveComplete>MoveComplete)|(?<renameRequested>RenameRequested)))$", RegexOptions.Compiled);

        private ScriptImportInfo ProcessOutput(List<ProcessOutputLine> processOutputLines)
        {
            var possibleExtraFiles = new List<string>();
            string mediaFile = null;
            var decision = ScriptImportDecision.MoveComplete;
            var importExtraFiles = true;

            foreach (var line in processOutputLines)
            {
                var match = OutputRegex.Match(line.Content);

                if (match.Groups["mediaFile"].Success)
                {
                    if (mediaFile is not null)
                    {
                        throw new ScriptImportException("Script output contains multiple media files. Only one media file can be returned.");
                    }

                    mediaFile = match.Groups["fileName"].Value;

                    if (!MediaFileExtensions.Extensions.Contains(Path.GetExtension(mediaFile)))
                    {
                        throw new ScriptImportException("Script output contains invalid media file: {0}", mediaFile);
                    }
                    else if (!_diskProvider.FileExists(mediaFile))
                    {
                        throw new ScriptImportException("Script output contains non-existent media file: {0}", mediaFile);
                    }
                }
                else if (match.Groups["extraFile"].Success)
                {
                    var fileName = match.Groups["fileName"].Value;

                    if (!_diskProvider.FileExists(fileName))
                    {
                        _logger.Warn("Script output contains non-existent possible extra file: {0}", fileName);
                    }

                    possibleExtraFiles.Add(fileName);
                }
                else if (match.Groups["moveComplete"].Success)
                {
                    decision = ScriptImportDecision.MoveComplete;
                }
                else if (match.Groups["renameRequested"].Success)
                {
                    decision = ScriptImportDecision.RenameRequested;
                }
                else if (match.Groups["deferMove"].Success)
                {
                    decision = ScriptImportDecision.DeferMove;
                }
                else if (match.Groups["preventExtraImport"].Success)
                {
                    importExtraFiles = false;
                }
            }

            return new ScriptImportInfo(possibleExtraFiles, mediaFile, decision, importExtraFiles);
        }

        public ScriptImportDecision TryImport(string sourcePath, string destinationFilePath, LocalWork localWork, WorkFile workFile, TransferMode mode)
        {
            var series = localWork.Series;
            var oldFiles = localWork.OldFiles;
            var downloadClientInfo = localWork.DownloadItem?.DownloadClientInfo;
            var downloadId = localWork.DownloadItem?.DownloadId;

            if (!_configService.UseScriptImport)
            {
                return ScriptImportDecision.DeferMove;
            }

            var environmentVariables = new StringDictionary();

            environmentVariables.Add("Ocularr_SourcePath", sourcePath);
            environmentVariables.Add("Ocularr_DestinationPath", destinationFilePath);

            environmentVariables.Add("Ocularr_InstanceName", _configFileProvider.InstanceName);
            environmentVariables.Add("Ocularr_ApplicationUrl", _configService.ApplicationUrl);
            environmentVariables.Add("Ocularr_TransferMode", mode.ToString());

            environmentVariables.Add("Ocularr_Series_Id", series.Id.ToString());
            environmentVariables.Add("Ocularr_Series_Title", series.Title);
            environmentVariables.Add("Ocularr_Series_TitleSlug", series.TitleSlug);
            environmentVariables.Add("Ocularr_Series_Path", series.Path);
            environmentVariables.Add("Ocularr_Series_GutterId", series.ForeignSeriesId.ToString());
            environmentVariables.Add("Ocularr_Series_Ordering", series.Ordering.ToString());
            environmentVariables.Add("Ocularr_Series_OriginalLanguage", IsoLanguages.Get(series.OriginalLanguage).ThreeLetterCode);
            environmentVariables.Add("Ocularr_Series_Genres", string.Join("|", series.Genres));
            environmentVariables.Add("Ocularr_Series_Tags", string.Join("|", _tagRepository.GetTags(series.Tags).Select(t => t.Label)));

            environmentVariables.Add("Ocularr_WorkFile_WorkCount", localWork.Works.Count.ToString());
            environmentVariables.Add("Ocularr_WorkFile_WorkIds", string.Join(",", localWork.Works.Select(e => e.Id)));
            environmentVariables.Add("Ocularr_WorkFile_VolumeNumber", localWork.VolumeNumber.ToString());
            environmentVariables.Add("Ocularr_WorkFile_WorkNumbers", string.Join(",", localWork.Works.Select(e => e.Number)));
            environmentVariables.Add("Ocularr_WorkFile_WorkReleaseDates", string.Join(",", localWork.Works.Select(e => e.ReleaseDate)));
            environmentVariables.Add("Ocularr_WorkFile_WorkReleaseDatesUtc", string.Join(",", localWork.Works.Select(e => e.ReleaseDateUtc)));
            environmentVariables.Add("Ocularr_WorkFile_WorkTitles", string.Join("|", localWork.Works.Select(e => e.Title)));
            environmentVariables.Add("Ocularr_WorkFile_WorkOverviews", string.Join("|", localWork.Works.Select(e => e.Overview)));
            environmentVariables.Add("Ocularr_WorkFile_Quality", localWork.Quality.Quality.Name);
            environmentVariables.Add("Ocularr_WorkFile_QualityVersion", localWork.Quality.Revision.Version.ToString());
            environmentVariables.Add("Ocularr_WorkFile_ReleaseGroup", localWork.ReleaseGroup ?? string.Empty);
            environmentVariables.Add("Ocularr_WorkFile_SceneName", localWork.SceneName ?? string.Empty);

            environmentVariables.Add("Ocularr_Download_Client", downloadClientInfo?.Name ?? string.Empty);
            environmentVariables.Add("Ocularr_Download_Client_Type", downloadClientInfo?.Type ?? string.Empty);
            environmentVariables.Add("Ocularr_Download_Id", downloadId ?? string.Empty);

            if (localWork.MediaInfo == null)
            {
                _logger.Trace("ComicInfo is null for chapter file import. This may cause issues with the import script.");
            }
            else
            {
                environmentVariables.Add("Ocularr_WorkFile_ComicInfo_PageCount",
                    localWork.MediaInfo.PageCount.ToString());
                environmentVariables.Add("Ocularr_WorkFile_ComicInfo_ContainerFormat",
                    ComicInfoFormatter.FormatContainerFormat(localWork.MediaInfo));
                environmentVariables.Add("Ocularr_WorkFile_ComicInfo_ImageFormat",
                    ComicInfoFormatter.FormatImageFormat(localWork.MediaInfo));
                environmentVariables.Add("Ocularr_WorkFile_ComicInfo_ColorProfile",
                    ComicInfoFormatter.FormatColorSpace(localWork.MediaInfo));
                environmentVariables.Add("Ocularr_WorkFile_ComicInfo_Translation",
                    ComicInfoFormatter.FormatTranslation(localWork.MediaInfo));
                environmentVariables.Add("Ocularr_WorkFile_ComicInfo_ImageHeight",
                    localWork.MediaInfo.ImageHeight.ToString());
                environmentVariables.Add("Ocularr_WorkFile_ComicInfo_ImageWidth",
                    localWork.MediaInfo.ImageWidth.ToString());
                environmentVariables.Add("Ocularr_WorkFile_ComicInfo_Language",
                    localWork.MediaInfo.LanguageISO ?? string.Empty);
                environmentVariables.Add("Ocularr_WorkFile_ComicInfo_QualitySource",
                    localWork.MediaInfo.QualitySource.ToString());
                environmentVariables.Add("Ocularr_WorkFile_ComicInfo_Writers",
                    localWork.MediaInfo.Writers ?? string.Empty);
                environmentVariables.Add("Ocularr_WorkFile_ComicInfo_Colorists",
                    localWork.MediaInfo.Colorists ?? string.Empty);
                environmentVariables.Add("Ocularr_WorkFile_ComicInfo_Pencillers",
                    localWork.MediaInfo.Pencillers ?? string.Empty);
                environmentVariables.Add("Ocularr_WorkFile_ComicInfo_Inkers",
                    localWork.MediaInfo.Inkers ?? string.Empty);
                environmentVariables.Add("Ocularr_WorkFile_ComicInfo_Letterers",
                    localWork.MediaInfo.Letterers ?? string.Empty);
                environmentVariables.Add("Ocularr_WorkFile_ComicInfo_CoverArtists",
                    localWork.MediaInfo.CoverArtists ?? string.Empty);
                environmentVariables.Add("Ocularr_WorkFile_ComicInfo_Translators",
                    localWork.MediaInfo.Translators ?? string.Empty);
                environmentVariables.Add("Ocularr_WorkFile_ComicInfo_ContentRating",
                    localWork.MediaInfo.ContentRating ?? string.Empty);
                environmentVariables.Add("Ocularr_WorkFile_ComicInfo_StoryArc",
                    localWork.MediaInfo.StoryArc ?? string.Empty);
                environmentVariables.Add("Ocularr_WorkFile_ComicInfo_IsRightToLeft",
                    localWork.MediaInfo.IsRightToLeft.ToString());
                environmentVariables.Add("Ocularr_WorkFile_ComicInfo_IsUpscaled",
                    localWork.MediaInfo.IsUpscaled.ToString());
                environmentVariables.Add("Ocularr_WorkFile_ComicInfo_IsWebtoon",
                    localWork.MediaInfo.IsWebtoon.ToString());
                environmentVariables.Add("Ocularr_WorkFile_ComicInfo_IsCoverToCover",
                    localWork.MediaInfo.IsCoverToCover.ToString());
            }

            environmentVariables.Add("Ocularr_WorkFile_CustomFormat", string.Join("|", localWork.CustomFormats));
            environmentVariables.Add("Ocularr_WorkFile_CustomFormatScore", localWork.CustomFormatScore.ToString());

            if (oldFiles.Any())
            {
                environmentVariables.Add("Ocularr_DeletedRelativePaths", string.Join("|", oldFiles.Select(e => e.WorkFile.RelativePath)));
                environmentVariables.Add("Ocularr_DeletedPaths", string.Join("|", oldFiles.Select(e => Path.Combine(series.Path, e.WorkFile.RelativePath))));
                environmentVariables.Add("Ocularr_DeletedDateAdded", string.Join("|", oldFiles.Select(e => e.WorkFile.DateAdded)));
                environmentVariables.Add("Ocularr_DeletedRecycleBinPaths", string.Join("|", oldFiles.Select(e => e.RecycleBinPath ?? string.Empty)));
            }

            foreach (var link in _seriesExternalLinkService.GetBySeriesId(series.Id).GroupBy(l => l.Name).Select(g => g.First()))
            {
                environmentVariables.Add($"Ocularr_Series_{link.Name}Id", link.ExternalId);
            }

            _logger.Debug("Executing external script: {0}", _configService.ScriptImportPath);

            var processOutput = _processProvider.StartAndCapture(_configService.ScriptImportPath, $"\"{sourcePath}\" \"{destinationFilePath}\"", environmentVariables);

            _logger.Debug("Script Output: \r\n{0}", string.Join("\r\n", processOutput.Lines));

            if (processOutput.ExitCode != 0)
            {
                throw new ScriptImportException("Script exited with non-zero exit code: {0}", processOutput.ExitCode);
            }

            var scriptImportInfo = ProcessOutput(processOutput.Lines);

            var mediaFile = scriptImportInfo.MediaFile ?? destinationFilePath;
            localWork.PossibleExtraFiles = scriptImportInfo.PossibleExtraFiles;

            workFile.RelativePath = series.Path.GetRelativePath(mediaFile);
            workFile.Path = mediaFile;

            var exitCode = processOutput.ExitCode;

            localWork.ShouldImportExtras = scriptImportInfo.ImportExtraFiles;

            if (scriptImportInfo.Decision != ScriptImportDecision.DeferMove)
            {
                localWork.ScriptImported = true;
            }

            if (scriptImportInfo.Decision == ScriptImportDecision.RenameRequested)
            {
                workFile.MediaInfo = _comicFileInfoReader.GetComicInfo(mediaFile);
                workFile.Path = null;
            }

            return scriptImportInfo.Decision;
        }
    }
}
