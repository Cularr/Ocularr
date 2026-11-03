using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.Indexers;
using Ocularr.Http;

namespace Ocularr.Api.V1.DownloadProtocols
{
    [V1ApiController]
    public class DownloadProtocolController : Controller
    {
        private readonly IDownloadProtocolService _downloadProtocolService;

        public DownloadProtocolController(IDownloadProtocolService downloadProtocolService)
        {
            _downloadProtocolService = downloadProtocolService;
        }

        [HttpGet]
        [Produces("application/json")]
        public Ok<List<DownloadProtocolResource>> GetAll()
        {
            var resources = _downloadProtocolService.All()
                                                    .Select(p => new DownloadProtocolResource
                                                    {
                                                        Protocol = p,
                                                        Name = p.Name,
                                                        Kind = _downloadProtocolService.GetKind(p)
                                                    })
                                                    .ToList();

            return TypedResults.Ok(resources);
        }
    }
}
