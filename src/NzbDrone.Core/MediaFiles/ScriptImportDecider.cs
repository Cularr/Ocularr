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
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tags;

namespace NzbDrone.Core.MediaFiles
{
    public interface IImportScript
    {
        public ScriptImportDecision TryImport(string sourcePath, string destinationFilePath, LocalChapter localChapter, ChapterFile chapterFile, TransferMode mode);
    }

    public class ImportScriptService : IImportScript
    {
        private readonly IConfigFileProvider _configFileProvider;
        private readonly IComicFileInfoReader _comicFileInfoReader;
        private readonly IProcessProvider _processProvider;
        private readonly IConfigService _configService;
        private readonly IExternalLinkService _externalLinkService;
        private readonly ITagRepository _tagRepository;
        private readonly IDiskProvider _diskProvider;
        private readonly Logger _logger;

        public ImportScriptService(IProcessProvider processProvider,
                                   IComicFileInfoReader comicFileInfoReader,
                                   IConfigService configService,
                                   IConfigFileProvider configFileProvider,
                                   IExternalLinkService externalLinkService,
                                   ITagRepository tagRepository,
                                   IDiskProvider diskProvider,
                                   Logger logger)
        {
            _processProvider = processProvider;
            _comicFileInfoReader = comicFileInfoReader;
            _configService = configService;
            _configFileProvider = configFileProvider;
            _externalLinkService = externalLinkService;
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

        public ScriptImportDecision TryImport(string sourcePath, string destinationFilePath, LocalChapter localChapter, ChapterFile chapterFile, TransferMode mode)
        {
            var series = localChapter.Series;
            var oldFiles = localChapter.OldFiles;
            var downloadClientInfo = localChapter.DownloadItem?.DownloadClientInfo;
            var downloadId = localChapter.DownloadItem?.DownloadId;

            if (!_configService.UseScriptImport)
            {
                return ScriptImportDecision.DeferMove;
            }

            var environmentVariables = new StringDictionary();

            environmentVariables.Add("Sonarr_SourcePath", sourcePath);
            environmentVariables.Add("Sonarr_DestinationPath", destinationFilePath);

            environmentVariables.Add("Sonarr_InstanceName", _configFileProvider.InstanceName);
            environmentVariables.Add("Sonarr_ApplicationUrl", _configService.ApplicationUrl);
            environmentVariables.Add("Sonarr_TransferMode", mode.ToString());

            environmentVariables.Add("Sonarr_Series_Id", series.Id.ToString());
            environmentVariables.Add("Sonarr_Series_Title", series.Title);
            environmentVariables.Add("Sonarr_Series_TitleSlug", series.TitleSlug);
            environmentVariables.Add("Sonarr_Series_Path", series.Path);
            environmentVariables.Add("Sonarr_Series_BakaId", series.BakaId.ToString());
            environmentVariables.Add("Sonarr_Series_Ordering", series.Ordering.ToString());
            environmentVariables.Add("Sonarr_Series_OriginalLanguage", IsoLanguages.Get(series.OriginalLanguage).ThreeLetterCode);
            environmentVariables.Add("Sonarr_Series_Genres", string.Join("|", series.Genres));
            environmentVariables.Add("Sonarr_Series_Tags", string.Join("|", _tagRepository.GetTags(series.Tags).Select(t => t.Label)));

            environmentVariables.Add("Sonarr_ChapterFile_ChapterCount", localChapter.Chapters.Count.ToString());
            environmentVariables.Add("Sonarr_ChapterFile_ChapterIds", string.Join(",", localChapter.Chapters.Select(e => e.Id)));
            environmentVariables.Add("Sonarr_ChapterFile_VolumeNumber", localChapter.VolumeNumber.ToString());
            environmentVariables.Add("Sonarr_ChapterFile_ChapterNumbers", string.Join(",", localChapter.Chapters.Select(e => e.ChapterNumber)));
            environmentVariables.Add("Sonarr_ChapterFile_ChapterReleaseDates", string.Join(",", localChapter.Chapters.Select(e => e.ReleaseDate)));
            environmentVariables.Add("Sonarr_ChapterFile_ChapterReleaseDatesUtc", string.Join(",", localChapter.Chapters.Select(e => e.ReleaseDateUtc)));
            environmentVariables.Add("Sonarr_ChapterFile_ChapterTitles", string.Join("|", localChapter.Chapters.Select(e => e.Title)));
            environmentVariables.Add("Sonarr_ChapterFile_ChapterOverviews", string.Join("|", localChapter.Chapters.Select(e => e.Overview)));
            environmentVariables.Add("Sonarr_ChapterFile_Quality", localChapter.Quality.Quality.Name);
            environmentVariables.Add("Sonarr_ChapterFile_QualityVersion", localChapter.Quality.Revision.Version.ToString());
            environmentVariables.Add("Sonarr_ChapterFile_ReleaseGroup", localChapter.ReleaseGroup ?? string.Empty);
            environmentVariables.Add("Sonarr_ChapterFile_SceneName", localChapter.SceneName ?? string.Empty);

            environmentVariables.Add("Sonarr_Download_Client", downloadClientInfo?.Name ?? string.Empty);
            environmentVariables.Add("Sonarr_Download_Client_Type", downloadClientInfo?.Type ?? string.Empty);
            environmentVariables.Add("Sonarr_Download_Id", downloadId ?? string.Empty);

            if (localChapter.MediaInfo == null)
            {
                _logger.Trace("ComicInfo is null for chapter file import. This may cause issues with the import script.");
            }
            else
            {
                environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_PageCount",
                    localChapter.MediaInfo.PageCount.ToString());
                environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_ContainerFormat",
                    ComicInfoFormatter.FormatContainerFormat(localChapter.MediaInfo));
                environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_ImageFormat",
                    ComicInfoFormatter.FormatImageFormat(localChapter.MediaInfo));
                environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_ColorProfile",
                    ComicInfoFormatter.FormatColorSpace(localChapter.MediaInfo));
                environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_ImageHeight",
                    localChapter.MediaInfo.ImageHeight.ToString());
                environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_ImageWidth",
                    localChapter.MediaInfo.ImageWidth.ToString());
                environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_Language",
                    localChapter.MediaInfo.LanguageISO ?? string.Empty);
                environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_QualitySource",
                    localChapter.MediaInfo.QualitySource.ToString());
                environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_Writers",
                    localChapter.MediaInfo.Writers ?? string.Empty);
                environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_Colorists",
                    localChapter.MediaInfo.Colorists ?? string.Empty);
                environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_Pencillers",
                    localChapter.MediaInfo.Pencillers ?? string.Empty);
                environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_Inkers",
                    localChapter.MediaInfo.Inkers ?? string.Empty);
                environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_Letterers",
                    localChapter.MediaInfo.Letterers ?? string.Empty);
                environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_CoverArtists",
                    localChapter.MediaInfo.CoverArtists ?? string.Empty);
                environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_Translators",
                    localChapter.MediaInfo.Translators ?? string.Empty);
                environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_ContentRating",
                    localChapter.MediaInfo.ContentRating ?? string.Empty);
                environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_StoryArc",
                    localChapter.MediaInfo.StoryArc ?? string.Empty);
                environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_IsRightToLeft",
                    localChapter.MediaInfo.IsRightToLeft.ToString());
            }

            environmentVariables.Add("Sonarr_ChapterFile_CustomFormat", string.Join("|", localChapter.CustomFormats));
            environmentVariables.Add("Sonarr_ChapterFile_CustomFormatScore", localChapter.CustomFormatScore.ToString());

            if (oldFiles.Any())
            {
                environmentVariables.Add("Sonarr_DeletedRelativePaths", string.Join("|", oldFiles.Select(e => e.ChapterFile.RelativePath)));
                environmentVariables.Add("Sonarr_DeletedPaths", string.Join("|", oldFiles.Select(e => Path.Combine(series.Path, e.ChapterFile.RelativePath))));
                environmentVariables.Add("Sonarr_DeletedDateAdded", string.Join("|", oldFiles.Select(e => e.ChapterFile.DateAdded)));
                environmentVariables.Add("Sonarr_DeletedRecycleBinPaths", string.Join("|", oldFiles.Select(e => e.RecycleBinPath ?? string.Empty)));
            }

            var externalLinks = _externalLinkService.GetBySeriesId(series.Id);
            foreach (var link in externalLinks)
            {
                environmentVariables.Add($"Sonarr_Series_{link.Name}", link.ExternalId);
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
            localChapter.PossibleExtraFiles = scriptImportInfo.PossibleExtraFiles;

            chapterFile.RelativePath = series.Path.GetRelativePath(mediaFile);
            chapterFile.Path = mediaFile;

            var exitCode = processOutput.ExitCode;

            localChapter.ShouldImportExtras = scriptImportInfo.ImportExtraFiles;

            if (scriptImportInfo.Decision != ScriptImportDecision.DeferMove)
            {
                localChapter.ScriptImported = true;
            }

            if (scriptImportInfo.Decision == ScriptImportDecision.RenameRequested)
            {
                chapterFile.MediaInfo = _comicFileInfoReader.GetComicInfo(mediaFile);
                chapterFile.Path = null;
            }

            return scriptImportInfo.Decision;
        }
    }
}
