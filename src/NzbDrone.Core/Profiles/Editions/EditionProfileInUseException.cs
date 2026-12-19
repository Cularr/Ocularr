using System.Net;
using NzbDrone.Core.Exceptions;

namespace NzbDrone.Core.Profiles.Editions
{
    public class EditionProfileInUseException : NzbDroneClientException
    {
        public EditionProfileInUseException(string name)
            : base(HttpStatusCode.BadRequest, "EditionProfile [{0}] is in use.", name)
        {
        }
    }
}
