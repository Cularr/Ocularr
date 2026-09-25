using NzbDrone.Common.Exceptions;

namespace NzbDrone.Core.Parser
{
    public class InvalidVolumeException : NzbDroneException
    {
        public InvalidVolumeException(string message, params object[] args)
            : base(message, args)
        {
        }

        public InvalidVolumeException(string message)
            : base(message)
        {
        }
    }
}
