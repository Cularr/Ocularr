using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.MetadataSource.Credits
{
    public interface ISourceCreditRepository : IBasicRepository<SourceCredit>
    {
    }

    public class SourceCreditRepository : BasicRepository<SourceCredit>, ISourceCreditRepository
    {
        public SourceCreditRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }
    }
}
