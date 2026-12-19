using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Profiles.Editions
{
    public interface IEditionProfileRepository : IBasicRepository<EditionProfile>
    {
        bool Exists(int id);
    }

    public class EditionProfileRepository : BasicRepository<EditionProfile>, IEditionProfileRepository
    {
        public EditionProfileRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public bool Exists(int id)
        {
            return Query(p => p.Id == id).Count == 1;
        }
    }
}
