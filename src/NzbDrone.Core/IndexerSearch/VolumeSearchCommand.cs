using NzbDrone.Core.Messaging.Commands;

namespace NzbDrone.Core.IndexerSearch
{
    public class VolumeSearchCommand : Command
    {
        public int SeriesId { get; set; }
        public int VolumeWorkId { get; set; }
        public int? VolumeNumber { get; set; }

        public override bool SendUpdatesToClient => true;
    }
}
