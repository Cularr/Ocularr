using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Messaging;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.MetadataSource.Credits
{
    public interface ISourceCreditService
    {
        List<SourceCredit> All();
        string IconFolder { get; }
        string GetIconPath(string code);
    }

    public class SourceCreditService : ISourceCreditService, IExecute<RefreshSourceCreditsCommand>, IHandle<ApplicationStartedEvent>
    {
        private static readonly Regex CodeRegex = new(@"\A[a-z0-9_-]{1,50}\z", RegexOptions.Compiled);
        private static readonly string[] IconExtensions = { ".svg", ".png", ".jpg", ".webp" };

        private readonly ISourceCreditRepository _repository;
        private readonly IGutterSourceProxy _proxy;
        private readonly IDiskProvider _diskProvider;
        private readonly IManageCommandQueue _commandQueueManager;
        private readonly Logger _logger;
        private readonly string _iconFolder;

        public SourceCreditService(ISourceCreditRepository repository,
                                   IGutterSourceProxy proxy,
                                   IDiskProvider diskProvider,
                                   IAppFolderInfo appFolderInfo,
                                   IManageCommandQueue commandQueueManager,
                                   Logger logger)
        {
            _repository = repository;
            _proxy = proxy;
            _diskProvider = diskProvider;
            _commandQueueManager = commandQueueManager;
            _logger = logger;
            _iconFolder = Path.Combine(appFolderInfo.GetAppDataPath(), "SourceIcons");
        }

        public string IconFolder => _iconFolder;

        public List<SourceCredit> All()
        {
            return _repository.All().ToList();
        }

        public string GetIconPath(string code)
        {
            if (code == null || !CodeRegex.IsMatch(code))
            {
                return null;
            }

            return IconExtensions.Select(e => GetIconFile(code, e))
                                 .Where(f => _diskProvider.FileExists(f) && _diskProvider.GetFileSize(f) > 0)
                                 .OrderByDescending(_diskProvider.FileGetLastWrite)
                                 .FirstOrDefault();
        }

        public void Execute(RefreshSourceCreditsCommand message)
        {
            List<SourceCredit> sources;

            try
            {
                sources = _proxy.GetSources()
                                .Where(s => s?.Code != null && CodeRegex.IsMatch(s.Code) && s.Title.IsNotNullOrWhiteSpace())
                                .DistinctBy(s => s.Code)
                                .Select(s => new SourceCredit { Code = s.Code, Title = s.Title, Text = s.Text, Icon = s.Icon })
                                .ToList();
            }
            catch (Exception ex) when (ex is HttpException or HttpRequestException or WebException or JsonException)
            {
                _logger.Warn(ex, "Unable to fetch source credits from Gutter, keeping stored list");
                return;
            }

            if (sources.Empty())
            {
                _logger.Warn("Gutter returned no source credits, keeping stored list");
                return;
            }

            var stored = _repository.All().ToDictionary(s => s.Code);
            var removed = stored.Values.Where(s => sources.All(n => n.Code != s.Code)).ToList();

            foreach (var source in sources)
            {
                if (stored.TryGetValue(source.Code, out var existing))
                {
                    source.Id = existing.Id;
                }
            }

            var added = sources.Where(s => s.Id == 0).ToList();
            var updated = sources.Where(s => s.Id > 0).ToList();

            _repository.InsertMany(added);
            _repository.UpdateMany(updated);
            _repository.DeleteMany(removed.Select(s => s.Id).ToList());

            removed.ForEach(s => DeleteIcons(s.Code));
            sources.ForEach(UpdateIcon);
        }

        [EventHandleOrder(EventHandleOrder.Last)]
        public void Handle(ApplicationStartedEvent message)
        {
            _commandQueueManager.Push(new RefreshSourceCreditsCommand());
        }

        private void UpdateIcon(SourceCredit source)
        {
            if (source.Icon.IsNullOrWhiteSpace())
            {
                DeleteIcons(source.Code);
                return;
            }

            string partial = null;

            try
            {
                var icon = _proxy.GetIcon(source.Icon);

                if (icon == null)
                {
                    return;
                }

                var path = GetIconFile(source.Code, icon.Extension);
                partial = path + ".partial";

                _diskProvider.EnsureFolder(_iconFolder);
                _diskProvider.WriteAllBytes(partial, icon.Data);
                _diskProvider.MoveFile(partial, path, true);

                DeleteIcons(source.Code, icon.Extension);
            }
            catch (Exception ex) when (ex is HttpException or HttpRequestException or WebException)
            {
                _logger.Warn("Couldn't download icon for source {0}. {1}", source.Code, ex.Message);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Couldn't store icon for source {0}", source.Code);
            }
            finally
            {
                if (partial != null)
                {
                    DeleteFile(partial);
                }
            }
        }

        private void DeleteIcons(string code, string keepExtension = null)
        {
            foreach (var extension in IconExtensions.Where(e => e != keepExtension))
            {
                DeleteFile(GetIconFile(code, extension));
            }
        }

        private void DeleteFile(string file)
        {
            try
            {
                if (_diskProvider.FileExists(file))
                {
                    _diskProvider.DeleteFile(file);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.Warn("Couldn't delete {0}. {1}", file, ex.Message);
            }
        }

        private string GetIconFile(string code, string extension)
        {
            return Path.Combine(_iconFolder, code + extension);
        }
    }
}
