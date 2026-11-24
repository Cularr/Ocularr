using System.Collections.Generic;
using System.Linq;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Extras.Metadata;
using NzbDrone.Core.Extras.Metadata.Consumers.ComicInfo;
using NzbDrone.Core.Extras.Metadata.Consumers.ComicTags;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Extras.Metadata
{
    [TestFixture]
    public class MetadataFactoryFixture : CoreTest<MetadataFactory>
    {
        [Test]
        public void should_add_comic_tags_before_other_consumers()
        {
            var consumers = new List<IMetadata>
            {
                new ComicInfoMetadata(null, null, null, null, TestLogger),
                new ComicTagsMetadata()
            };

            Mocker.SetConstant<IEnumerable<IMetadata>>(consumers);
            Mocker.GetMock<IMetadataRepository>().Setup(s => s.All()).Returns(new List<MetadataDefinition>());

            Subject.Handle(new ApplicationStartedEvent());

            Mocker.GetMock<IMetadataRepository>()
                  .Verify(s => s.InsertMany(It.Is<IList<MetadataDefinition>>(d => d.First().Implementation == nameof(ComicTagsMetadata) && d.Count == 2)), Times.Once());
        }
    }
}
