using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.MetadataSource.Credits
{
    public class SourceCredit : ModelBase
    {
        public string Code { get; set; }
        public string Title { get; set; }
        public string Text { get; set; }
        public string Icon { get; set; }
    }
}
