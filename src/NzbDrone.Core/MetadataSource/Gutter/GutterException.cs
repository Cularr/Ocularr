using System;
using System.Net;
using NzbDrone.Core.Exceptions;

namespace NzbDrone.Core.MetadataSource.Gutter
{
    public class GutterException : NzbDroneClientException
    {
        public GutterException(string message)
            : base(HttpStatusCode.ServiceUnavailable, message)
        {
        }

        public GutterException(string message, params object[] args)
            : base(HttpStatusCode.ServiceUnavailable, message, args)
        {
        }

        public GutterException(string message, Exception innerException, params object[] args)
            : base(HttpStatusCode.ServiceUnavailable, message, innerException, args)
        {
        }
    }
}
