using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Cloud;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Http;
using NzbDrone.Common.Http.Dispatchers;
using NzbDrone.Common.Http.Proxy;
using NzbDrone.Common.TPL;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.AlternativeTitles;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Extras.Metadata;
using NzbDrone.Core.History;
using NzbDrone.Core.Http;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.BookMetadata;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.MetadataSource.Gutter;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Security;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.Framework
{
    public abstract class CoreTest : TestBase
    {
        [SetUp]
        public void CoreTestBaseSetup()
        {
            var disk = new Mock<IDiskProvider>();
            disk.Setup(d => d.FolderExists(It.IsAny<string>())).Returns<string>(Directory.Exists);
            disk.Setup(d => d.FileExists(It.IsAny<string>())).Returns<string>(File.Exists);
            disk.Setup(d => d.OpenReadStream(It.IsAny<string>())).Returns<string>(File.OpenRead);

            Mocker.SetConstant<IComicContainerInspector>(new ComicContainerInspector(disk.Object));
        }

        protected void UseRealHttp()
        {
            Mocker.GetMock<IPlatformInfo>().SetupGet(c => c.Version).Returns(new Version("3.0.0"));
            Mocker.GetMock<IOsInfo>().SetupGet(c => c.Version).Returns("1.0.0");
            Mocker.GetMock<IOsInfo>().SetupGet(c => c.Name).Returns("TestOS");
            Mocker.GetMock<IConfigFileProvider>().SetupGet(c => c.GutterBaseUrl).Returns("https://gutter.ocularr.ink/");

            Mocker.SetConstant<IHttpProxySettingsProvider>(new HttpProxySettingsProvider(Mocker.Resolve<ConfigService>()));
            Mocker.SetConstant<ICreateManagedWebProxy>(new ManagedWebProxyFactory(Mocker.Resolve<CacheManager>()));
            Mocker.SetConstant<ICertificateValidationService>(new X509CertificateValidationService(Mocker.Resolve<ConfigService>(), TestLogger));
            Mocker.SetConstant<IHttpDispatcher>(new ManagedHttpDispatcher(Mocker.Resolve<IHttpProxySettingsProvider>(), Mocker.Resolve<ICreateManagedWebProxy>(), Mocker.Resolve<ICertificateValidationService>(), Mocker.Resolve<UserAgentBuilder>(), Mocker.Resolve<CacheManager>(), TestLogger));
            Mocker.SetConstant<IHttpClient>(new HttpClient(Array.Empty<IHttpRequestInterceptor>(), Mocker.Resolve<CacheManager>(), Mocker.Resolve<RateLimitService>(), Mocker.Resolve<IHttpDispatcher>(), TestLogger));
            Mocker.SetConstant<IOcularrCloudRequestBuilder>(Mocker.Resolve<OcularrCloudRequestBuilder>());
            Mocker.SetConstant<IGutterRequestBuilder>(Mocker.Resolve<GutterRequestBuilder>());
        }

        protected void GivenRealDisk()
        {
            var disk = Mocker.GetMock<IDiskProvider>();
            disk.Setup(d => d.FolderExists(It.IsAny<string>())).Returns<string>(Directory.Exists);
            disk.Setup(d => d.FileExists(It.IsAny<string>())).Returns<string>(File.Exists);
            disk.Setup(d => d.CreateFolder(It.IsAny<string>())).Callback<string>(p => Directory.CreateDirectory(p));
            disk.Setup(d => d.EnsureFolder(It.IsAny<string>())).Callback<string>(p => Directory.CreateDirectory(p));
            disk.Setup(d => d.DeleteFolder(It.IsAny<string>(), It.IsAny<bool>())).Callback<string, bool>(Directory.Delete);
            disk.Setup(d => d.MoveFolder(It.IsAny<string>(), It.IsAny<string>())).Callback<string, string>(Directory.Move);
            disk.Setup(d => d.GetDirectories(It.IsAny<string>())).Returns<string>(Directory.GetDirectories);
            disk.Setup(d => d.GetFiles(It.IsAny<string>(), It.IsAny<bool>())).Returns<string, bool>((p, r) => Directory.GetFiles(p, "*", r ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly));
            disk.Setup(d => d.ReadAllText(It.IsAny<string>())).Returns<string>(File.ReadAllText);
            disk.Setup(d => d.WriteAllText(It.IsAny<string>(), It.IsAny<string>())).Callback<string, string>(File.WriteAllText);
            disk.Setup(d => d.CopyFile(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>())).Callback<string, string, bool>(File.Copy);
            disk.Setup(d => d.MoveFile(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>())).Callback<string, string, bool>(File.Move);
            disk.Setup(d => d.ReplaceFile(It.IsAny<string>(), It.IsAny<string>())).Callback<string, string>((s, d) => File.Move(s, d, true));
            disk.Setup(d => d.DeleteFile(It.IsAny<string>())).Callback<string>(File.Delete);
            disk.Setup(d => d.OpenReadStream(It.IsAny<string>())).Returns<string>(File.OpenRead);
            disk.Setup(d => d.OpenWriteStream(It.IsAny<string>())).Returns<string>(p => new FileStream(p, FileMode.Create));
            disk.Setup(d => d.FileGetLastWrite(It.IsAny<string>())).Returns<string>(File.GetLastWriteTimeUtc);
        }

        protected void GivenDownloadImport(bool grabbed = false)
        {
            Mocker.SetConstant<IDownloadSeriesResolver>(Mocker.Resolve<DownloadSeriesResolver>());
            Mocker.SetConstant<IImportFileCheck>(Mocker.Resolve<ImportFileCheck>());
            Mocker.SetConstant<ISplitChapterGroupingService>(new SplitChapterGroupingService(TestLogger));
            Mocker.SetConstant<IChapterBatchImporter>(Mocker.Resolve<ChapterBatchImporter>());

            Mocker.GetMock<ISeriesIdentificationService>()
                  .Setup(s => s.Identify(It.IsAny<List<string>>(), It.IsAny<IdentificationConfig>()))
                  .Returns(new List<LocalSeriesGroup>());

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.Find(It.IsAny<string>(), WorkHistoryEventType.Grabbed))
                  .Returns(grabbed ? new List<WorkHistory> { new WorkHistory { EventType = WorkHistoryEventType.Grabbed } } : new List<WorkHistory>());
        }

        protected void GivenCbzPageWriter()
        {
            Mocker.SetConstant<IComicCbzPageWriter>(new ComicCbzPageWriter(Mocker.Resolve<IComicArchiveService>(), Mocker.Resolve<IComicInfoXmlWriter>(), Mocker.Resolve<IDiskProvider>(), Mocker.Resolve<IComicContainerInspector>(), Mocker.Resolve<IComicPdfReader>(), Mocker.Resolve<IComicPdfPageImages>(), TestLogger));
        }

        protected void GivenPdfReader()
        {
            var decoder = new ComicPdfStreamDecoder();
            var inspector = new ComicPdfImageInspector(decoder);

            Mocker.SetConstant<IComicPdfSafety>(new ComicPdfSafety(decoder, new ComicPdfTokenizer()));
            Mocker.SetConstant<IComicPdfPageSampler>(new ComicPdfPageSampler(new ComicPdfColor(inspector)));
            Mocker.SetConstant<IComicPdfPageImages>(new ComicPdfPageImages(inspector));
            Mocker.SetConstant<IPdfMetadataReader>(Mocker.Resolve<PdfMetadataReader>());
            Mocker.SetConstant<IComicPdfReader>(Mocker.Resolve<ComicPdfReader>());
        }

        protected void GivenComicInfoReaders()
        {
            Mocker.SetConstant<IComicTagReader>(new ComicTagReader());
            Mocker.SetConstant<IComicEbookInfoReader>(new ComicEbookInfoReader(Mocker.Resolve<IDiskProvider>(), TestLogger));
        }

        protected void GivenComicTagServices()
        {
            Mocker.GetMock<IWorkService>().Setup(s => s.GetSeriesWorks(It.IsAny<int>())).Returns(new SeriesWorks());
            Mocker.GetMock<IWorkBindingRepository>().Setup(s => s.GetByChildWorkIds(It.IsAny<List<int>>())).Returns(new List<WorkBinding>());
            Mocker.GetMock<ISeriesTranslationService>().Setup(s => s.GetTranslations(It.IsAny<int>())).Returns(new List<SeriesTranslation>());
            Mocker.GetMock<IAlternativeTitleService>().Setup(s => s.GetAllTitlesForSeries(It.IsAny<int>())).Returns(new List<AlternativeTitle>());
            Mocker.SetConstant<IComicTagBuilder>(new ComicTagBuilder(Mocker.Resolve<ISeriesService>(), Mocker.Resolve<ISeriesRepository>(), Mocker.Resolve<IWorkService>(), Mocker.Resolve<IExternalLinkService>(), new ComicTagTitleService(Mocker.Resolve<IAlternativeTitleService>(), Mocker.Resolve<ISeriesTranslationService>()), new MarkdownTextConverter(), TestLogger));
            Mocker.SetConstant<IComicTagMapper>(new ComicTagMapper(Mocker.Resolve<IMetronInfoMapper>(), new MarkdownTextConverter()));
            Mocker.SetConstant<IComicTagPipeline>(new ComicTagPipeline(Mocker.Resolve<IMetadataFactory>(), TestLogger));
            Mocker.SetConstant<IComicTagMerger>(new ComicTagMerger(Mocker.Resolve<IComicTagMapper>(), Mocker.Resolve<IMetronInfoXmlWriter>(), TestLogger));
        }

        protected void GivenOwnFileCoverage()
        {
            GivenCoverage(works => WorkCoverage.Build(works, null, f => works.Where(w => w.FileState == WorkFileState.Direct && w.WorkFiles.Value.Contains(f)).ToList()));
        }

        protected void GivenCoverage(Func<List<Work>, WorkCoverage> coverage)
        {
            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetCoverage(It.IsAny<List<Work>>()))
                  .Returns(coverage);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetCoverage(It.IsAny<RemoteWork>()))
                  .Returns<RemoteWork>(r => coverage(r.Works));
        }
    }

    public abstract class CoreTest<TSubject> : CoreTest
        where TSubject : class
    {
        private TSubject _subject;

        [SetUp]
        public void CoreTestSetup()
        {
            _subject = null;
        }

        protected TSubject Subject
        {
            get
            {
                if (_subject == null)
                {
                    _subject = Mocker.Resolve<TSubject>();
                }

                return _subject;
            }
        }
    }
}
