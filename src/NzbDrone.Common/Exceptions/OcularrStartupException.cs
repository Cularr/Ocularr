using System;

namespace NzbDrone.Common.Exceptions
{
    public class OcularrStartupException : NzbDroneException
    {
        public OcularrStartupException(string message, params object[] args)
            : base("Ocularr failed to start: " + string.Format(message, args))
        {
        }

        public OcularrStartupException(string message)
            : base("Ocularr failed to start: " + message)
        {
        }

        public OcularrStartupException()
            : base("Ocularr failed to start")
        {
        }

        public OcularrStartupException(Exception innerException, string message, params object[] args)
            : base("Ocularr failed to start: " + string.Format(message, args), innerException)
        {
        }

        public OcularrStartupException(Exception innerException, string message)
            : base("Ocularr failed to start: " + message, innerException)
        {
        }

        public OcularrStartupException(Exception innerException)
            : base("Ocularr failed to start: " + innerException.Message)
        {
        }
    }
}
