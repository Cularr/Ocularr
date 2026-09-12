using System;
using NzbDrone.Common.Exceptions;

namespace NzbDrone.Core.Plugins.Sources
{
    public class PluginSourceException : NzbDroneException
    {
        public PluginSourceException(string message)
            : base(message)
        {
        }

        public PluginSourceException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
