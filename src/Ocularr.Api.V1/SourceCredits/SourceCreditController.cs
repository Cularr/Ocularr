using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MetadataSource.Credits;
using Ocularr.Http;
using Ocularr.Http.Frontend.Mappers;

namespace Ocularr.Api.V1.SourceCredits
{
    [V1ApiController]
    public class SourceCreditController : Controller
    {
        private readonly ISourceCreditService _sourceCreditService;
        private readonly IConfigFileProvider _configFileProvider;
        private readonly ICacheBreakerProvider _cacheBreakerProvider;

        public SourceCreditController(ISourceCreditService sourceCreditService, IConfigFileProvider configFileProvider, ICacheBreakerProvider cacheBreakerProvider)
        {
            _sourceCreditService = sourceCreditService;
            _configFileProvider = configFileProvider;
            _cacheBreakerProvider = cacheBreakerProvider;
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
                                                    IconUrl = _sourceCreditService.GetIconPath(s.Code) == null ? null : _configFileProvider.UrlBase + _cacheBreakerProvider.AddCacheBreakerToPath($"/SourceIcons/{s.Code}")
                                                })
                                                .ToList();

            return TypedResults.Ok(resources);
        }
    }
}
