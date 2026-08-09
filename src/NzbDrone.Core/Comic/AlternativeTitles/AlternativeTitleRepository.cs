using System.Collections.Generic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Comic.AlternativeTitles
{
    public interface IAlternativeTitleRepository : IBasicRepository<AlternativeTitle>
    {
        List<AlternativeTitle> FindBySeriesId(int seriesId);
        List<AlternativeTitle> FindByCleanTitles(List<string> cleanTitles);
        void DeleteForSeries(List<int> seriesIds);
    }

    public class AlternativeTitleRepository : BasicRepository<AlternativeTitle>, IAlternativeTitleRepository
    {
        public AlternativeTitleRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public List<AlternativeTitle> FindBySeriesId(int seriesId)
        {
            return Query(x => x.SeriesId == seriesId);
        }

        public List<AlternativeTitle> FindByCleanTitles(List<string> cleanTitles)
        {
            return Query(x => cleanTitles.Contains(x.CleanTitle));
        }

        public void DeleteForSeries(List<int> seriesIds)
        {
            Delete(x => seriesIds.Contains(x.SeriesId));
        }
    }
}
