using System;
using System.IO;
using Microsoft.AspNetCore.Http;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MetadataSource.Credits;
using Ocularr.Http.Extensions;

namespace Ocularr.Http.Frontend.Mappers
{
    public class SourceCreditIconMapper : StaticResourceMapperBase
    {
        private const string Prefix = "/SourceIcons/";

        private readonly ISourceCreditService _sourceCreditService;

        public SourceCreditIconMapper(ISourceCreditService sourceCreditService, IDiskProvider diskProvider, Logger logger)
            : base(diskProvider, logger)
        {
            _sourceCreditService = sourceCreditService;
        }

        protected override string FolderPath => _sourceCreditService.IconFolder;

        protected override string MapPath(string resourceUrl)
        {
            return _sourceCreditService.GetIconPath(resourceUrl.Substring(Prefix.Length)) ?? FolderPath;
        }

        public override bool CanHandle(string resourceUrl)
        {
            return resourceUrl.StartsWith(Prefix, StringComparison.InvariantCultureIgnoreCase);
        }

        protected override Stream GetContentStream(HttpContext context, string filePath)
        {
            context.Response.Headers.SandboxUntrustedContent();

            return base.GetContentStream(context, filePath);
        }
    }
}
