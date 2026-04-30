using NzbDrone.Common.Exceptions;

namespace NzbDrone.Core.Parser
{
    public class InvalidDateException : NzbDroneException
    {
        public bool ShouldReject { get; }

        public InvalidDateException(string message, bool shouldReject, params object[] args)
            : base(message, args)
        {
            ShouldReject = shouldReject;
        }

        public InvalidDateException(string message, params object[] args)
            : base(message, args)
        {
        }

        public InvalidDateException(string message)
            : base(message)
        {
        }
    }
}
