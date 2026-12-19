using System;
using NzbDrone.Core.Messaging.Commands;

namespace NzbDrone.Core.Comic.Commands
{
    public class ApplyEditionProfileCommand : Command
    {
        public int EditionProfileId { get; set; }
        public DateTime UpdatedAt { get; set; }

        public ApplyEditionProfileCommand()
        {
        }

        public ApplyEditionProfileCommand(int editionProfileId)
        {
            EditionProfileId = editionProfileId;
            UpdatedAt = DateTime.UtcNow;
        }

        public override bool SendUpdatesToClient => true;
    }
}
