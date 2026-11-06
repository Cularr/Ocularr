using System;
using NLog;
using NzbDrone.Core.Plugins.Sources;

namespace NzbDrone.Core.Plugins
{
    public interface IPluginSourceMatcher
    {
        bool IsSourceOf(PluginSourceDefinition source, string owner, string name);
        string GetSourceKey(PluginSourceDefinition source);
    }

    public class PluginSourceMatcher : IPluginSourceMatcher
    {
        private readonly IPluginSourceFactory _sourceFactory;
        private readonly Logger _logger;

        public PluginSourceMatcher(IPluginSourceFactory sourceFactory, Logger logger)
        {
            _sourceFactory = sourceFactory;
            _logger = logger;
        }

        public bool IsSourceOf(PluginSourceDefinition source, string owner, string name)
        {
            try
            {
                var key = _sourceFactory.GetInstance(source).GetPluginKey();

                return key.Owner != null && Plugin.IsSameKey(key, new PluginKey(owner, name));
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, "Unable to read plugin source {0}", source.Name);
                return false;
            }
        }

        public string GetSourceKey(PluginSourceDefinition source)
        {
            try
            {
                return _sourceFactory.GetInstance(source).GetSourceKey();
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, "Unable to read plugin source {0}", source.Name);
                return null;
            }
        }
    }
}
