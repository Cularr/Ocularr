using System;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.ImportLists.Exclusions
{
    public class ImportListExclusion : ModelBase
    {
        public Guid ForeignSeriesId { get; set; }
        public string Title { get; set; }
    }
}
