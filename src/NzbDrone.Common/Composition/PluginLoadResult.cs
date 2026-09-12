using System;
using System.Collections.Generic;
using System.Reflection;

namespace NzbDrone.Common.Composition
{
    public sealed record PluginLoadResult(List<Assembly> Plugins, List<WeakReference> PluginReferences, bool AllLoaded);
}
