using System.Collections.Generic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.DataAugmentation.Scene
{
    public interface ISceneMappingRepository : IBasicRepository<SceneMapping>
    {
        List<SceneMapping> FindByBakaid(int bakaId);
        List<SceneMapping> GetAllByType(string providerName);
        void ClearByProvider(string providerName);
    }

    public class SceneMappingRepository : BasicRepository<SceneMapping>, ISceneMappingRepository
    {
        public SceneMappingRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public List<SceneMapping> FindByBakaid(int bakaId)
        {
            return Query(x => x.BakaId == bakaId);
        }

        public List<SceneMapping> GetAllByType(string providerName)
        {
            return Query(x => x.ProviderName == providerName);
        }

        public void ClearByProvider(string providerName)
        {
            Delete(s => s.ProviderName == providerName);
        }

        public void ClearById(int id)
        {
            Delete(s => s.BakaId == id);
        }
    }
}
