using System;

namespace NzbDrone.Core.MetadataSource
{
    public sealed record WorkReplacement(Guid OldId, Guid NewId);
}
