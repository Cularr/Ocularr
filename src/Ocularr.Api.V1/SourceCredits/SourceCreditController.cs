using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MetadataSource.Credits;
using Ocularr.Http;

namespace Ocularr.Api.V1.SourceCredits
{
    [V1ApiController]
    public class SourceCreditController : Controller
    {
        private static readonly Dictionary<string, string> ContentTypes = new()
        {
            { ".svg", "image/svg+xml" },
            { ".png", "image/png" },
            { ".jpg", "image/jpeg" },
            { ".webp", "image/webp" }
        };

        private readonly ISourceCreditService _sourceCreditService;
        private readonly IConfigFileProvider _configFileProvider;

        public SourceCreditController(ISourceCreditService sourceCreditService, IConfigFileProvider configFileProvider)
        {
            _sourceCreditService = sourceCreditService;
            _configFileProvider = configFileProvider;
        }

        [HttpGet]
        [Produces("application/json")]
        public Ok<List<SourceCreditResource>> GetAll()
        {
            var resources = _sourceCreditService.All()
                                                .OrderBy(s => s.Title, StringComparer.OrdinalIgnoreCase)
                                                .Select(s => new SourceCreditResource
                                                {
                                                    Code = s.Code,
                                                    Title = s.Title,
                                                    Text = s.Text,
                                                    IconUrl = _sourceCreditService.GetIconPath(s.Code) == null ? null : $"{_configFileProvider.UrlBase}/api/v1/sourcecredit/{s.Code}/icon"
                                                })
                                                .ToList();

            return TypedResults.Ok(resources);
        }

        [HttpGet("{code}/icon")]
        [Produces("image/svg+xml", "image/png", "image/jpeg", "image/webp")]
        public Results<PhysicalFileHttpResult, NotFound> GetIcon(string code)
        {
            var path = _sourceCreditService.GetIconPath(code);

            if (path == null || !ContentTypes.TryGetValue(Path.GetExtension(path), out var contentType))
            {
                return TypedResults.NotFound();
            }

            Response.Headers["X-Content-Type-Options"] = "nosniff";
            Response.Headers["Content-Security-Policy"] = "default-src 'none'; style-src 'unsafe-inline'; sandbox";

            return TypedResults.PhysicalFile(path, contentType);
        }
    }
}
