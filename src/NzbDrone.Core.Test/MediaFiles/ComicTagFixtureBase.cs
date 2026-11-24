using System.Collections.Generic;
using System.IO;
using System.Linq;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    public abstract class ComicTagFixtureBase<TSubject> : CoreTest<TSubject>
        where TSubject : class
    {
        protected WorkFile _file;

        [SetUp]
        public void Setup()
        {
            GivenComicTagServices();

            _file = new WorkFile
            {
                Series = new Series { Title = "Test Manga", OriginalLanguage = Language.Japanese },
                Works = new List<Work> { new Work { Number = 1 } },
                Languages = new List<Language> { Language.English },
                MediaInfo = new ComicMediaInfoModel { LanguageISO = "en" }
            };

            Mocker.GetMock<ILinkedWorkFileService>()
                  .Setup(s => s.FindCopies(It.IsAny<WorkFile>()))
                  .Returns(new List<WorkFile>());
        }

        protected ComicInfoModel Build(WorkFile workFile)
        {
            var builder = Mocker.Resolve<IComicTagBuilder>();
            var tagSeries = builder.GetTagSeries(workFile);

            return tagSeries == null ? null : builder.BuildComicInfo(workFile, tagSeries);
        }

        protected void GivenEditions(params WorkCollection[] collections)
        {
            _file.Series.Value.Id = 1;
            _file.Works.Value[0].Id = 10;
            _file.Languages = new List<Language> { Language.Unknown };
            _file.MediaInfo.LanguageISO = null;

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(1))
                  .Returns(new SeriesWorks
                  {
                      Works = _file.Works.Value.ToList(),
                      Collections = collections.ToList(),
                      Members = collections.Select(c => new WorkCollectionMember { CollectionId = c.Id, WorkId = 10 }).ToList()
                  });
        }

        protected void GivenEditionWorks(SeriesStatusType status, params Work[] works)
        {
            _file.Series.Value.Id = 1;
            _file.Series.Value.Status = status;

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(1))
                  .Returns(new SeriesWorks { Works = works.ToList() });
        }

        protected void GivenWritableFile(WriteComicTagsFormat format, MetronInfoModel existingMetronInfo)
        {
            _file.Path = @"C:\library\Test Manga\Chapter 1.cbz".AsOsAgnostic();

            Mocker.SetConstant<IMetronInfoXmlWriter>(new MetronInfoXmlWriter());

            GivenComicTagServices();

            Mocker.GetMock<IConfigService>().SetupGet(s => s.WriteComicTags).Returns(WriteComicTagsType.AllFiles);
            Mocker.GetMock<IConfigService>().SetupGet(s => s.WriteComicTagsFormat).Returns(format);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(_file.Path)).Returns(true);
            Mocker.GetMock<IComicArchiveWriter>().Setup(s => s.CanWrite(_file.Path)).Returns(true);
            Mocker.GetMock<IComicArchiveMetadataReader>().Setup(s => s.ExtractComicInfo(_file.Path)).Returns(Build(_file));
            Mocker.GetMock<IComicArchiveMetadataReader>().Setup(s => s.ExtractMetronInfo(_file.Path)).Returns(existingMetronInfo);

            Mocker.GetMock<IMetronInfoMapper>()
                  .Setup(s => s.ConvertFromComicInfo(It.IsAny<ComicInfoModel>(), It.IsAny<Series>()))
                  .Returns(() => new MetronInfoModel { Number = "1" });
        }

        protected List<WorkFile> GivenRetagFiles(int count, params int[] failing)
        {
            GivenWritableFile(WriteComicTagsFormat.ComicInfo, null);

            var series = new Series { Id = 1, Title = "Test Manga", Path = @"C:\library\Test Manga".AsOsAgnostic() };
            var files = Enumerable.Range(1, count).Select(i => new WorkFile
            {
                Id = i,
                SeriesId = 1,
                Series = series,
                RelativePath = $"Chapter {i}.cbz",
                Works = new List<Work> { new Work { Number = i } },
                Languages = new List<Language> { Language.English },
                MediaInfo = new ComicMediaInfoModel { LanguageISO = "en" }
            }).ToList();

            Mocker.GetMock<ISeriesService>().Setup(s => s.GetSeries(1)).Returns(series);
            Mocker.GetMock<IMediaFileService>().Setup(s => s.Get(It.IsAny<IEnumerable<int>>())).Returns(files);
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesBySeries(1)).Returns(files);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(It.IsAny<string>())).Returns(true);
            Mocker.GetMock<IComicArchiveWriter>().Setup(s => s.CanWrite(It.IsAny<string>())).Returns(true);
            Mocker.GetMock<IComicArchiveWriter>()
                  .Setup(s => s.WriteMetadata(It.IsAny<string>(), It.IsAny<ComicInfoModel>(), It.IsAny<MetronInfoModel>()))
                  .Callback<string, ComicInfoModel, MetronInfoModel>((path, _, _) =>
                  {
                      if (failing.Any(f => path.EndsWith($"Chapter {f}.cbz")))
                      {
                          throw new IOException("Disk full");
                      }
                  });

            return files;
        }
    }
}
