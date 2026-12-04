using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Notifications.LANraragi;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.NotificationTests.LANraragi
{
    public abstract class LANraragiServiceFixtureBase : CoreTest<LANraragiService>
    {
        protected const string SeriesGuid = "3f8a2c1e-7b4d-4e9a-9c2f-1d5e6a7b8c9d";
        protected const string SeriesTag = "ocularr:" + SeriesGuid;

        protected LANraragiSettings _settings;
        protected Series _series;
        protected List<WorkFile> _files;
        protected Dictionary<string, string> _ids;
        protected int _sleeps;

        [SetUp]
        public void SetupService()
        {
            _settings = new LANraragiSettings { Host = "localhost", ApiKey = "test-api-key" };
            _series = Builder<Series>.CreateNew()
                                     .With(s => s.Id = 7)
                                     .With(s => s.Title = "Sousou no Frieren")
                                     .With(s => s.ForeignSeriesId = System.Guid.Parse(SeriesGuid))
                                     .With(s => s.Path = "/data/Manga/Sousou no Frieren")
                                     .Build();
            _files = new List<WorkFile>();
            _ids = new Dictionary<string, string>();
            _sleeps = 0;

            Subject.Sleep = _ => _sleeps++;

            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesBySeries(_series.Id)).Returns(_files);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(It.IsAny<string>())).Returns<string>(File.Exists);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(It.IsAny<string>())).Returns<string>(Directory.Exists);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.OpenReadStream(It.IsAny<string>())).Returns<string>(p => new FileStream(p, FileMode.Open, FileAccess.Read));
            Mocker.GetMock<IComicTagBuilder>()
                  .Setup(s => s.GetTagSeries(It.IsAny<WorkFile>()))
                  .Returns<WorkFile>(f => new ComicTagSeries(_series, _series, new List<string>()));
            Mocker.GetMock<ILANraragiProxy>().Setup(s => s.GetTankoubons(_settings)).Returns(new List<LANraragiTankoubonResource>());
            Mocker.GetMock<ILANraragiProxy>().Setup(s => s.CreateTankoubon(_settings, It.IsAny<string>(), It.IsAny<string>())).Returns("TANK_1688616437");
        }

        protected string GivenFile(int volume, int size = 600000, bool known = true, string tags = "date_added:1553537258", string number = null)
        {
            var path = GetTempFilePath();
            var data = new byte[size];
            new System.Random(volume).NextBytes(data);
            File.WriteAllBytes(path, data);

            var id = System.Convert.ToHexString(SHA1.HashData(data.Take(512000).ToArray())).ToLowerInvariant();
            var file = new WorkFile { Id = volume, SeriesId = _series.Id, Path = path, VolumeNumber = volume };
            _files.Add(file);
            _ids[path] = id;

            Mocker.GetMock<IComicTagBuilder>()
                  .Setup(s => s.BuildTag(file, It.IsAny<ComicTagSeries>()))
                  .Returns(new ComicTag { Series = "Sousou no Frieren", Title = $"Sousou no Frieren Vol. {volume}", Volume = number == null ? volume : 1, Number = number ?? volume.ToString(), Writer = "Kanehito Yamada" });

            Mocker.GetMock<ILANraragiProxy>()
                  .Setup(s => s.GetMetadata(_settings, id))
                  .Returns(known ? new LANraragiMetadataResource { Id = id, Title = Path.GetFileNameWithoutExtension(path), Tags = tags } : null);

            return id;
        }

        protected void GivenKnownAfter(string id, int unknownRounds)
        {
            var sequence = Mocker.GetMock<ILANraragiProxy>().SetupSequence(s => s.GetMetadata(_settings, id));

            for (var i = 0; i < unknownRounds; i++)
            {
                sequence = sequence.Returns((LANraragiMetadataResource)null);
            }

            sequence.Returns(new LANraragiMetadataResource { Id = id, Title = string.Empty, Tags = string.Empty });
        }

        protected void GivenSeriesTankoubon()
        {
            Mocker.GetMock<ILANraragiProxy>()
                  .Setup(s => s.GetTankoubons(_settings))
                  .Returns(new List<LANraragiTankoubonResource> { new() { Id = "TANK_1688616500", Name = "Sousou no Frieren", Tags = SeriesTag, Archives = new List<string> { "28697b96f0ac5858be2614ed10ca47742c9522fd" } } });
        }
    }
}
