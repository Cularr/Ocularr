using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using FluentValidation.Results;
using NLog;
using NuGet.Versioning;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Core.ThingiProvider;

namespace NzbDrone.Core.Plugins.Sources
{
    public abstract class PluginSourceBase<TSettings> : IPluginSource
        where TSettings : IProviderConfig, new()
    {
        private const int MaxRedirects = 5;

        protected readonly IHttpClient _httpClient;
        protected readonly IPluginSourceCache _cache;
        protected readonly IPlatformInfo _platformInfo;
        protected readonly IDiskProvider _diskProvider;
        protected readonly IPluginPackageService _pluginPackageService;
        protected readonly Logger _logger;

        protected PluginSourceBase(IHttpClient httpClient, IPluginSourceCache cache, IPlatformInfo platformInfo, IDiskProvider diskProvider, IPluginPackageService pluginPackageService, Logger logger)
        {
            _httpClient = httpClient;
            _cache = cache;
            _platformInfo = platformInfo;
            _diskProvider = diskProvider;
            _pluginPackageService = pluginPackageService;
            _logger = logger;
        }

        public abstract string Name { get; }

        public Type ConfigContract => typeof(TSettings);

        public virtual ProviderMessage Message => null;

        public virtual IEnumerable<ProviderDefinition> DefaultDefinitions => Enumerable.Empty<ProviderDefinition>();

        public virtual ProviderDefinition Definition { get; set; }

        protected TSettings Settings => (TSettings)Definition.Settings;

        protected string Framework => PluginReleaseRules.GetFramework(_platformInfo);

        protected bool AllowStale { get; private set; } = true;

        public abstract PluginKey GetPluginKey();

        public abstract string GetSourceKey();

        public abstract RemotePlugin GetLatestRelease(bool refresh = false);

        public abstract void ExtractPackage(string packageFile, string destination);

        public PluginUpdateDecision Evaluate(InstalledPlugin installed, RemotePlugin latest)
        {
            if (latest == null)
            {
                return new PluginUpdateDecision(PluginUpdateKind.None, null, "No compatible release found");
            }

            if (latest.ArtifactKey != null && installed.Rejected.Contains(latest.ArtifactKey))
            {
                return new PluginUpdateDecision(PluginUpdateKind.None, latest, "Release was rolled back");
            }

            if (installed.Receipt is { SourceKey: not null } recorded &&
                (!string.Equals(recorded.SourceKey, latest.SourceKey, StringComparison.Ordinal) ||
                 !string.Equals(recorded.Channel, latest.Tree, StringComparison.Ordinal)))
            {
                return new PluginUpdateDecision(PluginUpdateKind.Switch, latest, "Plugin source or branch changed");
            }

            var receipt = installed.TrustedReceipt;

            if (receipt == null)
            {
                var fileVersion = GetComparableFileVersion(installed.FileVersion);

                return fileVersion == null
                    ? new PluginUpdateDecision(PluginUpdateKind.Unknown, latest, "Installed version is unknown")
                    : VersionComparer.Default.Compare(latest.Version, fileVersion) switch
                    {
                        > 0 => new PluginUpdateDecision(PluginUpdateKind.Upgrade, latest, "Newer version, install it once to enable automatic updates", false),
                        0 => new PluginUpdateDecision(PluginUpdateKind.Unknown, latest, "Installed files were not installed by Ocularr, reinstall to track updates", false),
                        _ => new PluginUpdateDecision(PluginUpdateKind.None, latest, "Installed version is newer", false)
                    };
            }

            var installedVersion = receipt.GetVersion();

            if (installedVersion == null)
            {
                return new PluginUpdateDecision(PluginUpdateKind.Unknown, latest, "Installed version is unknown");
            }

            return VersionComparer.Default.Compare(latest.Version, installedVersion) switch
            {
                > 0 => new PluginUpdateDecision(PluginUpdateKind.Upgrade, latest, "Newer version"),
                0 => EvaluateSameVersion(receipt, latest),
                _ => new PluginUpdateDecision(PluginUpdateKind.None, latest, "Installed version is newer")
            };
        }

        protected virtual NuGetVersion GetComparableFileVersion(NuGetVersion version)
        {
            return version;
        }

        protected virtual PluginUpdateDecision EvaluateSameVersion(PluginReceipt receipt, RemotePlugin latest)
        {
            return new PluginUpdateDecision(PluginUpdateKind.None, latest, "Up to date");
        }

        public virtual void DownloadPackage(RemotePlugin release, string packageFile)
        {
            using var file = _diskProvider.OpenWriteStream(packageFile);
            using var limited = new LimitedStream(file, PluginPackageService.MaxPackageBytes);

            var request = new HttpRequest(release.PackageUrl);
            request.Headers.Accept = "application/octet-stream";
            request.RequestTimeout = TimeSpan.FromMinutes(5);

            var response = Execute(request, limited);

            if (response.HasHttpError)
            {
                throw new HttpException(request, response);
            }

            if (response.Headers.ContentType?.Contains("text/html") ?? false)
            {
                throw new HttpException(request, response, "Site responded with html content.");
            }

            if (release.Sha256.IsNotNullOrWhiteSpace())
            {
                file.Position = 0;

                if (!Convert.ToHexString(SHA256.HashData(file)).Equals(release.Sha256, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidDataException($"Plugin package {release.PackageUrl} does not match its published SHA-256 digest");
                }
            }
        }

        public virtual ValidationResult Test()
        {
            var failures = new List<ValidationFailure>();

            try
            {
                AllowStale = false;

                if (GetLatestRelease(true) == null)
                {
                    failures.Add(new ValidationFailure(string.Empty, "No compatible release found, check the logs for details"));
                }
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Unable to test plugin source");
                failures.Add(new ValidationFailure(string.Empty, $"Unable to reach plugin source: {ex.Message}"));
            }
            finally
            {
                AllowStale = true;
            }

            return new ValidationResult(failures);
        }

        public virtual object RequestAction(string stage, IDictionary<string, string> query)
        {
            return null;
        }

        protected virtual bool ShouldAuthenticate(HttpUri url)
        {
            return false;
        }

        protected virtual void Authenticate(HttpRequest request)
        {
        }

        protected HttpResponse Execute(HttpRequest request, Stream responseStream = null)
        {
            for (var redirects = 0; ; redirects++)
            {
                EnsureSecure(request.Url);

                request.AllowAutoRedirect = false;
                request.SuppressHttpError = true;

                if (ShouldAuthenticate(request.Url))
                {
                    Authenticate(request);
                }

                if (responseStream != null)
                {
                    responseStream.SetLength(0);
                    responseStream.Position = 0;
                    request.ResponseStream = responseStream;
                }

                HttpResponse response;

                try
                {
                    response = _httpClient.Execute(request);
                }
                catch (Exception ex) when (ex is WebException or HttpRequestException or TaskCanceledException or TimeoutException)
                {
                    throw new PluginSourceException($"Unable to reach {request.Url.Host}: {ex.Message}", ex);
                }

                if (!response.HasHttpRedirect)
                {
                    return response;
                }

                if (redirects >= MaxRedirects)
                {
                    throw new HttpException(request, response, "Too many redirects");
                }

                var location = request.Url + new HttpUri(response.Headers.GetSingleValue("Location"));
                var accept = request.Headers.Accept;

                if (request.Url.Scheme == "https" && location.Scheme != "https")
                {
                    throw new InvalidOperationException($"Plugin sources must not redirect from HTTPS to HTTP: {location.FullUri}");
                }

                request = new HttpRequest(location.FullUri)
                {
                    RequestTimeout = request.RequestTimeout
                };
                request.Headers.Accept = accept;
            }
        }

        private static void EnsureSecure(HttpUri url)
        {
            if (!PluginReleaseRules.IsSecureUrl(url.FullUri))
            {
                throw new InvalidOperationException($"Plugin sources must use HTTPS: {url.FullUri}");
            }
        }

        protected static bool IsSameOrigin(HttpUri url, string baseUrl)
        {
            return Uri.TryCreate(url.FullUri, UriKind.Absolute, out var left) &&
                   Uri.TryCreate(baseUrl, UriKind.Absolute, out var right) &&
                   Uri.Compare(left, right, UriComponents.SchemeAndServer, UriFormat.Unescaped, StringComparison.OrdinalIgnoreCase) == 0;
        }

        private sealed class LimitedStream : Stream
        {
            private readonly Stream _inner;
            private readonly long _maxBytes;

            public LimitedStream(Stream inner, long maxBytes)
            {
                _inner = inner;
                _maxBytes = maxBytes;
            }

            public override bool CanRead => _inner.CanRead;
            public override bool CanSeek => _inner.CanSeek;
            public override bool CanWrite => _inner.CanWrite;
            public override long Length => _inner.Length;

            public override long Position
            {
                get => _inner.Position;
                set => _inner.Position = value;
            }

            public override void Flush() => _inner.Flush();
            public override int Read(byte[] buffer, int offset, int count) => _inner.Read(buffer, offset, count);
            public override long Seek(long offset, SeekOrigin origin) => _inner.Seek(offset, origin);
            public override void SetLength(long value) => _inner.SetLength(value);

            public override void Write(byte[] buffer, int offset, int count)
            {
                EnsureCapacity(count);
                _inner.Write(buffer, offset, count);
            }

            public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
            {
                return WriteAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();
            }

            public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
            {
                EnsureCapacity(buffer.Length);
                return _inner.WriteAsync(buffer, cancellationToken);
            }

            private void EnsureCapacity(int count)
            {
                if (_inner.Position + count > _maxBytes)
                {
                    throw new InvalidDataException($"Plugin package is larger than {_maxBytes} bytes");
                }
            }
        }
    }
}
