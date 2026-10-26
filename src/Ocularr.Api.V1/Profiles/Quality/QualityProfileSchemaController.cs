using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.Profiles.Qualities;
using Ocularr.Http;

namespace Ocularr.Api.V1.Profiles.Quality
{
    [V1ApiController("qualityprofile/schema")]
    public class QualityProfileSchemaController : Controller
    {
        private readonly IQualityProfileService _profileService;

        public QualityProfileSchemaController(IQualityProfileService profileService)
        {
            _profileService = profileService;
        }

        [HttpGet]
        [Produces("application/json")]
        public Ok<QualityProfileResource> GetSchema()
        {
            var qualityProfile = _profileService.GetDefaultProfile(string.Empty);

            return TypedResults.Ok(qualityProfile.ToResource());
        }
    }
}
