using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.Works
{
    public interface IWorkCutoffService
    {
        PagingSpec<Work> WorksWhereCutoffUnmet(PagingSpec<Work> pagingSpec, HashSet<int> seriesTags = null, List<int> quality = null);
    }

    public class WorkCutoffService : IWorkCutoffService
    {
        private readonly IWorkRepository _workRepository;
        private readonly IQualityProfileService _qualityProfileService;

        public WorkCutoffService(IWorkRepository workRepository, IQualityProfileService qualityProfileService)
        {
            _workRepository = workRepository;
            _qualityProfileService = qualityProfileService;
        }

        public PagingSpec<Work> WorksWhereCutoffUnmet(PagingSpec<Work> pagingSpec, HashSet<int> seriesTags = null, List<int> quality = null)
        {
            var qualitiesBelowCutoff = new List<QualitiesBelowCutoff>();
            var profiles = _qualityProfileService.All();

            // Get all items less than the cutoff
            foreach (var profile in profiles)
            {
                var cutoff = profile.UpgradeAllowed ? profile.Cutoff : profile.FirststAllowedQuality().Id;
                var cutoffIndex = profile.GetIndex(cutoff);
                var belowCutoff = profile.Items.Take(cutoffIndex.Index).ToList();

                if (belowCutoff.Any())
                {
                    qualitiesBelowCutoff.Add(new QualitiesBelowCutoff(profile.Id, belowCutoff.SelectMany(i => i.GetQualities().Select(q => q.Id))));
                }
            }

            if (qualitiesBelowCutoff.Empty())
            {
                pagingSpec.Records = new List<Work>();

                return pagingSpec;
            }

            return _workRepository.WorksWhereCutoffUnmet(pagingSpec, qualitiesBelowCutoff, false, seriesTags, quality);
        }
    }
}
