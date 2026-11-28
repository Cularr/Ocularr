using System.Collections.Generic;
using System.IO;
using System.Linq;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.AlternativeTitles;
using NzbDrone.Core.Extras.Metadata;
using NzbDrone.Core.Extras.Metadata.Consumers.ComicTags;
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
                LanguageDetected = true,
                MediaInfo = new ComicMediaInfoModel { LanguageISO = "en" }
            };

            Mocker.GetMock<ILinkedWorkFileService>()
                  .Setup(s => s.FindCopies(It.IsAny<WorkFile>()))
                  .Returns(new List<WorkFile>());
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

        protected void GivenWritablePath(string path, ComicTagTestFormat format, ComicTagsWriteMode? mode = ComicTagsWriteMode.AllFiles)
        {
            Mocker.SetConstant<IMetronInfoXmlWriter>(new MetronInfoXmlWriter());

            GivenComicTagServices();

            GivenComicTags(mode, format);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(path)).Returns(true);
            Mocker.GetMock<IComicArchiveWriter>().Setup(s => s.CanWrite(path)).Returns(true);
        }

        protected void GivenWritableFile(ComicTagTestFormat format, MetronInfoModel existingMetronInfo, ComicInfoModel existingComicInfo = null, ComicTagsWriteMode? mode = ComicTagsWriteMode.AllFiles)
        {
            _file.Path ??= @"C:\library\Test Manga\Chapter 1.cbz".AsOsAgnostic();

            GivenWritablePath(_file.Path, format, mode);
            Mocker.GetMock<IComicArchiveMetadataReader>().Setup(s => s.ExtractComicInfo(_file.Path)).Returns(existingComicInfo ?? BuildComicInfo(_file));
            Mocker.GetMock<IComicArchiveMetadataReader>().Setup(s => s.ExtractMetronInfo(_file.Path)).Returns(existingMetronInfo);

            Mocker.GetMock<IMetronInfoMapper>()
                  .Setup(s => s.ConvertFromComicInfo(It.IsAny<ComicInfoModel>(), It.IsAny<Series>()))
                  .Returns(() => new MetronInfoModel { Number = "1" });
        }

        protected void GivenComicTags(ComicTagsWriteMode? mode, ComicTagTestFormat format = ComicTagTestFormat.ComicInfo, bool scrub = false, params IMetadata[] others)
        {
            var settings = new ComicTagsMetadataSettings
            {
                WriteMode = (int)(mode ?? ComicTagsWriteMode.NewFiles),
                WriteComicInfo = format is ComicTagTestFormat.ComicInfo or ComicTagTestFormat.Both or ComicTagTestFormat.ExistingOnly,
                WriteMetronInfo = format is ComicTagTestFormat.MetronInfo or ComicTagTestFormat.Both or ComicTagTestFormat.ExistingOnly,
                ExistingFormatsOnly = format == ComicTagTestFormat.ExistingOnly,
                Scrub = scrub
            };

            var consumers = mode.HasValue
                ? new List<IMetadata> { new ComicTagsMetadata { Definition = new MetadataDefinition { Id = 1, Enable = true, Settings = settings } } }
                : new List<IMetadata>();

            consumers.AddRange(others);

            Mocker.GetMock<IMetadataFactory>().Setup(s => s.Enabled()).Returns(consumers);
        }

        protected ComicInfoModel BuildComicInfo(WorkFile workFile)
        {
            var builder = Mocker.Resolve<IComicTagBuilder>();
            var tagSeries = builder.GetTagSeries(workFile);

            return tagSeries == null ? null : Mocker.Resolve<IComicTagMapper>().ToComicInfo(builder.BuildTag(workFile, tagSeries), null, ComicTagMapper.SpaceSeparator);
        }

        protected List<WorkFile> GivenRetagFiles(int count, params int[] failing)
        {
            GivenWritableFile(ComicTagTestFormat.ComicInfo, null);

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

        protected void GivenComicTagServices()
        {
            Mocker.GetMock<IWorkService>().Setup(s => s.GetSeriesWorks(It.IsAny<int>())).Returns(new SeriesWorks());
            Mocker.GetMock<IWorkBindingRepository>().Setup(s => s.GetByChildWorkIds(It.IsAny<List<int>>())).Returns(new List<WorkBinding>());
            Mocker.GetMock<ISeriesTranslationService>().Setup(s => s.GetTranslations(It.IsAny<int>())).Returns(new List<SeriesTranslation>());
            Mocker.GetMock<IAlternativeTitleService>().Setup(s => s.GetAllTitlesForSeries(It.IsAny<int>())).Returns(new List<AlternativeTitle>());
            Mocker.SetConstant<IComicTagBuilder>(new ComicTagBuilder(Mocker.Resolve<ISeriesService>(), Mocker.Resolve<ISeriesRepository>(), Mocker.Resolve<IWorkService>(), Mocker.Resolve<ISeriesExternalLinkService>(), new ComicTagTitleService(Mocker.Resolve<IAlternativeTitleService>(), Mocker.Resolve<ISeriesTranslationService>()), new MarkdownTextConverter(), TestLogger));
            Mocker.SetConstant<IComicTagMapper>(new ComicTagMapper(Mocker.Resolve<IMetronInfoMapper>(), new MarkdownTextConverter()));
            Mocker.SetConstant<IComicTagPipeline>(new ComicTagPipeline(Mocker.Resolve<IMetadataFactory>(), TestLogger));
            Mocker.SetConstant<IComicTagMerger>(new ComicTagMerger(Mocker.Resolve<IComicTagMapper>(), Mocker.Resolve<IMetronInfoXmlWriter>(), TestLogger));
        }
    }
}
