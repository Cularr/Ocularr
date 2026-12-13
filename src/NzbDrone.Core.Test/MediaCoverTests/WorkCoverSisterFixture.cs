using System.Collections.Generic;
using System.IO;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.MediaCoverTests
{
    [TestFixture]
    public class WorkCoverSisterFixture : CoreTest<WorkCoverService>
    {
        private const string SisterUrl = "https://images.example/volumes/paperback-1.jpg";
        private const string WrongUrl = "https://images.example/volumes/hardcover-1.jpg";

        private Work _digital;
        private Work _paperback;
        private WorkCollection _digitalEdition;
        private WorkCollection _paperbackEdition;
        private SeriesWorks _seriesWorks;

        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IAppFolderInfo>(new AppFolderInfo(Mocker.Resolve<IStartupContext>()));

            _digital = GivenVolume(5, null);
            _paperback = GivenVolume(6, SisterUrl);
            _digitalEdition = GivenEdition(1, WorkCollectionMedium.Digital);
            _paperbackEdition = GivenEdition(2, WorkCollectionMedium.Paperback);

            _seriesWorks = new SeriesWorks
            {
                Works = new List<Work> { _digital, _paperback },
                Collections = new List<WorkCollection> { _digitalEdition, _paperbackEdition },
                Members = new List<WorkCollectionMember>
                {
                    new() { SeriesId = 2, CollectionId = 1, WorkId = 5, Position = 1 },
                    new() { SeriesId = 2, CollectionId = 2, WorkId = 6, Position = 1 }
                }
            };

            GivenCached(_paperback, SisterUrl);
        }

        private static Work GivenVolume(int id, string url)
        {
            var work = new Work { Id = id, SeriesId = 2, Kind = WorkKind.Volume, Number = 1 };

            if (url != null)
            {
                work.Images.Add(new MediaCover.MediaCover(MediaCoverTypes.Poster, url));
            }

            return work;
        }

        private static WorkCollection GivenEdition(int id, WorkCollectionMedium medium)
        {
            return new WorkCollection { Id = id, SeriesId = 2, Kind = WorkKind.Volume, Language = "en", Medium = medium, EditionName = "Deluxe Edition" };
        }

        private void GivenCached(Work work, string url)
        {
            var path = Path.Combine(Mocker.Resolve<IAppFolderInfo>().GetMediaCoverPath(), "works", work.Id.ToString(), url.SHA256Hash()[..20] + ".jpg");

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(path))
                  .Returns(true);
        }

        private static string LocalUrl(Work work, string url)
        {
            return "/MediaCover/works/" + work.Id + "/" + url.SHA256Hash()[..20] + ".jpg";
        }

        [Test]
        public void should_lend_cover_of_sister_volume()
        {
            Subject.ConvertToLocalUrls(_digital, _seriesWorks).Should().ContainSingle()
                   .Which.Url.Should().Be(LocalUrl(_paperback, SisterUrl));
        }

        [TestCase("ja", "Deluxe Edition", 1)]
        [TestCase("en", "Collector's Edition", 1)]
        [TestCase("en", "Deluxe Edition", 2)]
        public void should_only_lend_cover_of_same_language_edition_and_number(string language, string editionName, int number)
        {
            var other = GivenVolume(4, WrongUrl);
            var otherEdition = GivenEdition(3, WorkCollectionMedium.Hardcover);

            other.Number = number;
            otherEdition.Language = language;
            otherEdition.EditionName = editionName;

            _seriesWorks.Works.Add(other);
            _seriesWorks.Collections.Add(otherEdition);
            _seriesWorks.Members.Add(new WorkCollectionMember { SeriesId = 2, CollectionId = 3, WorkId = 4, Position = 1 });
            GivenCached(other, WrongUrl);

            Subject.ConvertToLocalUrls(_digital, _seriesWorks).Should().ContainSingle()
                   .Which.Url.Should().Be(LocalUrl(_paperback, SisterUrl));
        }
    }
}
