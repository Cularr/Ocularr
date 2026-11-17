using System;

namespace NzbDrone.Core.Datastore
{
    public readonly record struct ColumnKey(Type Entity, string Member);
}
