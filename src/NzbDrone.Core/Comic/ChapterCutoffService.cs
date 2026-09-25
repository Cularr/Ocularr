using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.Comic
{
    public interface IChapterCutoffService
    {
        PagingSpec<Chapter> ChaptersWhereCutoffUnmet(PagingSpec<Chapter> pagingSpec, HashSet<int> seriesTags = null, List<int> quality = null);
    }

    public class ChapterCutoffService : IChapterCutoffService
    {
        private readonly IChapterRepository _chapterRepository;
        private readonly IQualityProfileService _qualityProfileService;

        public ChapterCutoffService(IChapterRepository chapterRepository, IQualityProfileService qualityProfileService)
        {
            _chapterRepository = chapterRepository;
            _qualityProfileService = qualityProfileService;
        }

        public PagingSpec<Chapter> ChaptersWhereCutoffUnmet(PagingSpec<Chapter> pagingSpec, HashSet<int> seriesTags = null, List<int> quality = null)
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
                pagingSpec.Records = new List<Chapter>();

                return pagingSpec;
            }

            return _chapterRepository.ChaptersWhereCutoffUnmet(pagingSpec, qualitiesBelowCutoff, false, seriesTags, quality);
        }
    }
}
