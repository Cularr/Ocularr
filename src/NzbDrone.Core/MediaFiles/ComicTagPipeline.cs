using System;
using System.Linq;
using NLog;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Extras.Metadata;

namespace NzbDrone.Core.MediaFiles
{
    public interface IComicTagPipeline
    {
        ComicTag Apply(Series series, WorkFile workFile, ComicTag tag);
    }

    public class ComicTagPipeline : IComicTagPipeline
    {
        private readonly IMetadataFactory _metadataFactory;
        private readonly Logger _logger;

        public ComicTagPipeline(IMetadataFactory metadataFactory, Logger logger)
        {
            _metadataFactory = metadataFactory;
            _logger = logger;
        }

        public ComicTag Apply(Series series, WorkFile workFile, ComicTag tag)
        {
            foreach (var consumer in _metadataFactory.Enabled().OrderBy(c => c.Definition.Id))
            {
                try
                {
                    tag = consumer.ChapterTags(series, workFile, tag) ?? tag;
                }
                catch (Exception ex)
                {
                    _logger.Warn(ex, "{0} failed to change tags for {1}", consumer.Definition.Name, workFile);
                }
            }

            return tag;
        }
    }
}
