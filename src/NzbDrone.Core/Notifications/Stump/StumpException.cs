using System;
using NzbDrone.Common.Exceptions;

namespace NzbDrone.Core.Notifications.Stump
{
    public class StumpException : NzbDroneException
    {
        public StumpException(string message)
            : base(message)
        {
        }

        public StumpException(string message, Exception innerException, params object[] args)
            : base(message, innerException, args)
        {
        }
    }
}
