using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles.ChapterImport.Specifications;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Specifications
{
    [TestFixture]
    public class MatchesFolderEditionFixture : CoreTest<MatchesFolderSpecification>
    {
        [Test]
        public void should_accept_volume_of_other_edition_than_folder_pack()
        {
            var japanese = new Work { Id = 1, Kind = WorkKind.Volume, Number = 1 };
            var english = new Work { Id = 2, Kind = WorkKind.Volume, Number = 1 };
            var japaneseThird = new Work { Id = 3, Kind = WorkKind.Volume, Number = 3 };

            var seriesWorks = new SeriesWorks();
            seriesWorks.Works.AddRange(new[] { japanese, english, japaneseThird });
            seriesWorks.Collections.Add(new WorkCollection { Id = 1, Kind = WorkKind.Volume, Language = "ja" });
            seriesWorks.Collections.Add(new WorkCollection { Id = 2, Kind = WorkKind.Volume, Language = "en" });
            seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = 1, WorkId = japanese.Id });
            seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = 1, WorkId = japaneseThird.Id });
            seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = 2, WorkId = english.Id });

            var localWork = new LocalWork
            {
                Series = new Series { Id = 1 },
                SeriesWorks = seriesWorks,
                FileChapterInfo = new ParsedWorkInfo { ReleaseTitle = "Series Title v01", VolumeNumbers = [1], FullVolume = true },
                FolderChapterInfo = new ParsedWorkInfo { ReleaseTitle = "Series Title v01-03", VolumeNumbers = [1, 2, 3], FullVolume = true }
            };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetWorks(It.Is<ParsedWorkInfo>(p => p.ReleaseTitle == "Series Title v01-03"), It.IsAny<Series>(), seriesWorks))
                  .Returns(new List<Work> { japanese, japaneseThird });

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetWorks(localWork.FileChapterInfo, It.IsAny<Series>(), seriesWorks))
                  .Returns(new List<Work> { english });

            Subject.IsSatisfiedBy(localWork, null).Accepted.Should().BeTrue();
        }
    }
}
