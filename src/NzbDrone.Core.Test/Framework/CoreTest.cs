using System;
using System.Collections.Generic;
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
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Extras.Metadata;
using NzbDrone.Core.Extras.Metadata.Consumers.ComicTags;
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

        protected void GivenPdfLayout()
        {
            var decoder = new ComicPdfStreamDecoder();
            var inspector = new ComicPdfImageInspector(decoder);

            Mocker.SetConstant<IComicPdfSafety>(new ComicPdfSafety(decoder, new ComicPdfTokenizer()));
            Mocker.SetConstant<IComicPdfPageSampler>(new ComicPdfPageSampler(new ComicPdfColor(inspector)));
            Mocker.SetConstant<IComicPdfPageImages>(new ComicPdfPageImages(inspector));
        }

        protected void GivenCbzPageWriter()
        {
            Mocker.SetConstant<IComicCbzPageWriter>(new ComicCbzPageWriter(Mocker.Resolve<IComicArchiveService>(), Mocker.Resolve<IComicInfoXmlWriter>(), Mocker.Resolve<IDiskProvider>(), Mocker.Resolve<IComicPdfReader>(), Mocker.Resolve<IComicPdfPageImages>(), TestLogger));
        }

        protected void GivenPdfReader()
        {
            GivenPdfLayout();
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
            Mocker.SetConstant<IComicTagBuilder>(new ComicTagBuilder(Mocker.Resolve<ISeriesService>(), Mocker.Resolve<ISeriesRepository>(), Mocker.Resolve<IWorkService>(), TestLogger));
            Mocker.SetConstant<IComicTagMapper>(new ComicTagMapper(Mocker.Resolve<IMetronInfoMapper>()));
            Mocker.SetConstant<IComicTagPipeline>(new ComicTagPipeline(Mocker.Resolve<IMetadataFactory>(), TestLogger));
            Mocker.SetConstant<IComicTagMerger>(new ComicTagMerger(Mocker.Resolve<IComicTagMapper>(), Mocker.Resolve<IMetronInfoMapper>(), Mocker.Resolve<IMetronInfoXmlWriter>(), TestLogger));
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
