using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Comic
{
    public interface ISeriesExternalLinkRepository : IBasicRepository<ExternalLink>
    {
        List<ExternalLink> GetBySeriesId(int seriesId);
        ExternalLink FindBySeriesIdAndName(int seriesId, string name);
        ExternalLink FindByExternalId(string name, string externalId);
        ExternalLink FindByUrl(string url);
        void DeleteBySeriesId(int seriesId);
    }

    public class SeriesExternalLinkRepository : BasicRepository<ExternalLink>, ISeriesExternalLinkRepository
    {
        public SeriesExternalLinkRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public List<ExternalLink> GetBySeriesId(int seriesId)
        {
            return Query(x => x.SeriesId == seriesId).ToList();
        }

        public ExternalLink FindBySeriesIdAndName(int seriesId, string name)
        {
            return Query(x => x.SeriesId == seriesId && x.Name == name).FirstOrDefault();
        }

        public ExternalLink FindByExternalId(string name, string externalId)
        {
            return Query(x => x.Name == name && x.ExternalId == externalId).FirstOrDefault();
        }

        public ExternalLink FindByUrl(string url)
        {
            return Query(x => x.Url == url).FirstOrDefault();
        }

        public void DeleteBySeriesId(int seriesId)
        {
            Delete(x => x.SeriesId == seriesId);
        }
    }
}
