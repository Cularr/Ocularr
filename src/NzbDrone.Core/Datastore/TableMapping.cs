using System;
using System.Collections.Generic;
using System.Linq;
using Dapper;
using NzbDrone.Common.Reflection;
using NzbDrone.Core.Authentication;
using NzbDrone.Core.AutoTagging.Specifications;
using NzbDrone.Core.Blocklisting;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.AlternativeTitles;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.CustomFilters;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Datastore.Converters;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.History;
using NzbDrone.Core.Download.Pending;
using NzbDrone.Core.Extras.Metadata;
using NzbDrone.Core.Extras.Metadata.Files;
using NzbDrone.Core.Extras.Others;
using NzbDrone.Core.History;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.ImportLists.Exclusions;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Instrumentation;
using NzbDrone.Core.Jobs;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.MetadataSource.Credits;
using NzbDrone.Core.Notifications;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Plugins;
using NzbDrone.Core.Plugins.Sources;
using NzbDrone.Core.Profiles;
using NzbDrone.Core.Profiles.Delay;
using NzbDrone.Core.Profiles.Editions;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Profiles.Releases;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.RemotePathMappings;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Tags;
using NzbDrone.Core.ThingiProvider;
using NzbDrone.Core.Update.History;
using NzbDrone.Core.Works;
using static Dapper.SqlMapper;

namespace NzbDrone.Core.Datastore
{
    public static class TableMapping
    {
        private static readonly List<Type> PluginTypes = new();
        private static bool _registeringPluginTypes;

        static TableMapping()
        {
            Mapper = new TableMapper();
        }

        public static TableMapper Mapper { get; private set; }

        public static void Map()
        {
            RegisterMappers();

            Mapper.Entity<Config>("Config").RegisterModel();

            Mapper.Entity<RootFolder>("RootFolders").RegisterModel()
                  .Ignore(r => r.Accessible)
                  .Ignore(r => r.IsEmpty)
                  .Ignore(r => r.FreeSpace)
                  .Ignore(r => r.TotalSpace)
                  .Ignore(r => r.UnsortedItems);

            Mapper.Entity<ScheduledTask>("ScheduledTasks").RegisterModel()
                  .Ignore(i => i.Priority);

            Mapper.Entity<IndexerDefinition>("Indexers").RegisterModel()
                  .Ignore(x => x.ImplementationName)
                  .Ignore(i => i.Enable)
                  .Ignore(i => i.Protocol)
                  .Ignore(i => i.SupportsRss)
                  .Ignore(i => i.SupportsSearch);

            Mapper.Entity<ImportListDefinition>("ImportLists").RegisterModel()
                  .Ignore(x => x.ImplementationName)
                  .Ignore(i => i.ListType)
                  .Ignore(i => i.MinRefreshInterval)
                  .Ignore(i => i.Enable);

            Mapper.Entity<PluginSourceDefinition>("PluginSources").RegisterModel()
                  .Ignore(x => x.ImplementationName)
                  .Ignore(i => i.Enable);

            Mapper.Entity<PluginDefinition>("Plugins").RegisterModel()
                  .Ignore(x => x.ImplementationName)
                  .Ignore(i => i.Enable);

            Mapper.Entity<ImportListItemInfo>("ImportListItems").RegisterModel()
                   .Ignore(i => i.ImportList);

            Mapper.Entity<NotificationDefinition>("Notifications").RegisterModel()
                  .Ignore(x => x.ImplementationName)
                  .Ignore(i => i.SupportsOnGrab)
                  .Ignore(i => i.SupportsOnDownload)
                  .Ignore(i => i.SupportsOnImportComplete)
                  .Ignore(i => i.SupportsOnUpgrade)
                  .Ignore(i => i.SupportsOnRename)
                  .Ignore(i => i.SupportsOnSeriesAdd)
                  .Ignore(i => i.SupportsOnSeriesDelete)
                  .Ignore(i => i.SupportsOnWorkFileDelete)
                  .Ignore(i => i.SupportsOnWorkFileDeleteForUpgrade)
                  .Ignore(i => i.SupportsOnHealthIssue)
                  .Ignore(i => i.SupportsOnHealthRestored)
                  .Ignore(i => i.SupportsOnApplicationUpdate)
                  .Ignore(i => i.SupportsOnManualInteractionRequired)
                  .Ignore(i => i.SupportsOnChapterRetag);

            Mapper.Entity<MetadataDefinition>("Metadata").RegisterModel()
                  .Ignore(x => x.ImplementationName)
                  .Ignore(d => d.Tags);

            Mapper.Entity<DownloadClientDefinition>("DownloadClients").RegisterModel()
                  .Ignore(x => x.ImplementationName)
                  .Ignore(d => d.Protocol);

            Mapper.Entity<AlternativeTitle>("AlternativeTitles").RegisterModel();

            Mapper.Entity<WorkHistory>("History").RegisterModel();

            Mapper.Entity<Series>("Series").RegisterModel()
                  .Ignore(s => s.RootFolderPath)
                  .Ignore(s => s.Translations)
                  .Ignore(s => s.ExternalLinks)
                  .Ignore(s => s.AlternativeTitles)
                  .HasOne(s => s.QualityProfile, s => s.QualityProfileId)
                  .HasOne(s => s.SelectedCollection, s => s.SelectedCollectionId ?? 0);

            Mapper.Entity<SeriesTranslation>("SeriesTranslations").RegisterModel();

            Mapper.Entity<WorkFile>("WorkFiles").RegisterModel()
                  .HasOne(f => f.Series, f => f.SeriesId)
                  .LazyLoad(x => x.Works,
                            (db, parent) => GetWorksForFile(db, parent),
                            t => t.Id > 0)
                  .Ignore(f => f.Path)
                  .Ignore(f => f.ConsumerData);

            Mapper.Entity<WorkFileWork>("WorkFileWorks").RegisterModel();

            Mapper.Entity<QualityDefinition>("QualityDefinitions").RegisterModel()
                  .Ignore(d => d.GroupName)
                  .Ignore(d => d.Weight)
                  .Ignore(d => d.MinSize)
                  .Ignore(d => d.MaxSize)
                  .Ignore(d => d.PreferredSize);

            Mapper.Entity<CustomFormat>("CustomFormats").RegisterModel();

            Mapper.Entity<QualityProfile>("QualityProfiles").RegisterModel();
            Mapper.Entity<QualityProfileQualityRank>("QualityProfileQualityRanks").RegisterModel();
            Mapper.Entity<Log>("Logs").RegisterModel();
            Mapper.Entity<NamingConfig>("NamingConfig").RegisterModel();
            Mapper.Entity<Blocklist>("Blocklist").RegisterModel();
            Mapper.Entity<MetadataFile>("MetadataFiles").RegisterModel();
            Mapper.Entity<OtherExtraFile>("ExtraFiles").RegisterModel();

            Mapper.Entity<PendingRelease>("PendingReleases").RegisterModel()
                  .Ignore(e => e.RemoteWork);

            Mapper.Entity<RemotePathMapping>("RemotePathMappings").RegisterModel();
            Mapper.Entity<Tag>("Tags").RegisterModel();
            Mapper.Entity<ReleaseProfile>("ReleaseProfiles").RegisterModel();

            Mapper.Entity<DelayProfile>("DelayProfiles").RegisterModel()
                  .Ignore(d => d.EnableUsenet)
                  .Ignore(d => d.EnableTorrent)
                  .Ignore(d => d.UsenetDelay)
                  .Ignore(d => d.TorrentDelay)
                  .Ignore(d => d.PreferredProtocol);
            Mapper.Entity<EditionProfile>("EditionProfiles").RegisterModel();
            Mapper.Entity<User>("Users").RegisterModel();
            Mapper.Entity<OidcLogout>("OidcLogouts").RegisterModel();
            Mapper.Entity<CommandModel>("Commands").RegisterModel()
                .Ignore(c => c.Message);

            Mapper.Entity<IndexerStatus>("IndexerStatus").RegisterModel();
            Mapper.Entity<DownloadClientStatus>("DownloadClientStatus").RegisterModel();
            Mapper.Entity<ImportListStatus>("ImportListStatus").RegisterModel();
            Mapper.Entity<NotificationStatus>("NotificationStatus").RegisterModel();

            Mapper.Entity<CustomFilter>("CustomFilters").RegisterModel();

            Mapper.Entity<DownloadHistory>("DownloadHistory").RegisterModel();

            Mapper.Entity<UpdateHistory>("UpdateHistory").RegisterModel();
            Mapper.Entity<ImportListExclusion>("ImportListExclusions").RegisterModel();

            Mapper.Entity<AutoTagging.AutoTag>("AutoTagging").RegisterModel();

            Mapper.Entity<ExternalLink>("SeriesExternalLinks").RegisterModel();
            Mapper.Entity<WorkExternalLink>("WorkExternalLinks").RegisterModel();

            Mapper.Entity<SourceCredit>("SourceCredits").RegisterModel();

            Mapper.Entity<Work>("Works").RegisterModel()
                  .MapToTable(w => w.SeriesId, "WorkLinks")
                  .MapToTable(w => w.Monitored, "WorkLinks")
                  .MapToTable(w => w.VolumeNumber, "WorkLinks")
                  .MapToTable(w => w.AbsoluteNumber, "WorkLinks")
                  .MapToTable(w => w.InEdition, "WorkLinks")
                  .MapToTable(w => w.InMonitoredEdition, "WorkLinks")
                  .MapToTable(w => w.LastSearchTime, "WorkLinks")
                  .MapToTable(w => w.Added, "WorkLinks")
                  .Ignore(w => w.AllTitles)
                  .Ignore(w => w.ExternalLinks)
                  .Ignore(w => w.HasFile)
                  .Ignore(w => w.HasExactReleaseDate)
                  .Ignore(w => w.HasPartialReleaseDate)
                  .Ignore(w => w.CoverYear)
                  .Ignore(w => w.LabelNumber)
                  .Ignore(w => w.EffectiveNumber)
                  .Ignore(w => w.HasNumber)
                  .Ignore(w => w.Series)
                  .Ignore(w => w.SeriesTitle)
                  .LazyLoad(w => w.WorkFiles,
                            (db, parent) => GetFilesForWork(db, parent.Id),
                            w => w.Id > 0);
            Mapper.Entity<WorkLink>("WorkLinks").RegisterModel();
            Mapper.Entity<WorkBinding>("WorkBindings").RegisterModel();
            Mapper.Entity<WorkCollection>("WorkCollections").RegisterModel()
                  .Ignore(c => c.Synthetic);
            Mapper.Entity<WorkCollectionMember>("WorkCollectionMembers").RegisterModel();
        }

        private static void RegisterMappers()
        {
            RegisterEmbeddedConverter();
            RegisterProviderSettingConverter();

            SqlMapper.RemoveTypeMap(typeof(DateTime));
            SqlMapper.AddTypeHandler(new DapperUtcConverter());
            SqlMapper.AddTypeHandler(new DapperQualityIntConverter());
            SqlMapper.AddTypeHandler(new EmbeddedDocumentConverter<List<QualityProfileQualityItem>>(new QualityIntConverter()));
            SqlMapper.AddTypeHandler(new EmbeddedDocumentConverter<List<ProfileFormatItem>>(new CustomFormatIntConverter()));
            SqlMapper.AddTypeHandler(new EmbeddedDocumentConverter<List<ICustomFormatSpecification>>(new CustomFormatSpecificationListConverter()));
            SqlMapper.AddTypeHandler(new EmbeddedDocumentConverter<List<IAutoTaggingSpecification>>(new AutoTaggingSpecificationConverter()));
            SqlMapper.AddTypeHandler(new EmbeddedDocumentConverter<QualityModel>(new QualityIntConverter()));
            SqlMapper.AddTypeHandler(new EmbeddedDocumentConverter<Dictionary<string, string>>());
            SqlMapper.AddTypeHandler(new EmbeddedDocumentConverter<IDictionary<string, string>>());
            SqlMapper.AddTypeHandler(new EmbeddedDocumentConverter<List<int>>());
            SqlMapper.AddTypeHandler(new EmbeddedDocumentConverter<List<ExternalLink>>());
            SqlMapper.AddTypeHandler(new EmbeddedDocumentConverter<List<KeyValuePair<string, int>>>());
            SqlMapper.AddTypeHandler(new EmbeddedDocumentConverter<KeyValuePair<string, int>>());
            SqlMapper.AddTypeHandler(new DapperLanguageIntConverter());
            SqlMapper.AddTypeHandler(new EmbeddedDocumentConverter<List<Language>>(new LanguageIntConverter()));
            SqlMapper.AddTypeHandler(new EmbeddedDocumentConverter<List<WorkTitle>>(new LanguageIntConverter()));
            SqlMapper.AddTypeHandler(new StringListConverter<List<string>>());
            SqlMapper.AddTypeHandler(new EmbeddedDocumentConverter<ParsedWorkInfo>(new QualityIntConverter(), new LanguageIntConverter()));
            SqlMapper.AddTypeHandler(new EmbeddedDocumentConverter<ReleaseInfo>());
            SqlMapper.AddTypeHandler(new EmbeddedDocumentConverter<PendingReleaseAdditionalInfo>());
            SqlMapper.AddTypeHandler(new EmbeddedDocumentConverter<HashSet<int>>());
            SqlMapper.AddTypeHandler(new OsPathConverter());
            SqlMapper.AddTypeHandler(new DownloadProtocolConverter());
            SqlMapper.RemoveTypeMap(typeof(Guid));
            SqlMapper.RemoveTypeMap(typeof(Guid?));
            SqlMapper.AddTypeHandler(new GuidConverter());
            SqlMapper.RemoveTypeMap(typeof(TimeSpan));
            SqlMapper.RemoveTypeMap(typeof(TimeSpan?));
            SqlMapper.AddTypeHandler(new TimeSpanConverter());
            SqlMapper.AddTypeHandler(new CommandConverter());
            SqlMapper.AddTypeHandler(new SystemVersionConverter());
        }

        public static void RegisterPluginTypes()
        {
            lock (PluginTypes)
            {
                foreach (var type in PluginTypes)
                {
                    SqlMapper.AddTypeHandler(type, null);
                }

                PluginTypes.Clear();
                SqlMapper.PurgeQueryCache();

                var pluginTypes = ReflectionExtensions.ImplementationsOf<IProviderConfig>()
                    .Concat(ReflectionExtensions.ImplementationsOf<IEmbeddedDocument>())
                    .Where(t => t.Assembly != typeof(TableMapping).Assembly && !t.ContainsGenericParameters)
                    .Distinct()
                    .ToList();

                _registeringPluginTypes = true;

                try
                {
                    RegisterProviderSettingConverter(pluginTypes.Where(t => typeof(IProviderConfig).IsAssignableFrom(t)));
                    RegisterEmbeddedConverter(pluginTypes.Where(t => typeof(IEmbeddedDocument).IsAssignableFrom(t)));
                }
                finally
                {
                    _registeringPluginTypes = false;
                }
            }
        }

        private static void RegisterProviderSettingConverter()
        {
            RegisterProviderSettingConverter(typeof(IProviderConfig).Assembly.ImplementationsOf<IProviderConfig>()
                .Where(x => !x.ContainsGenericParameters));
        }

        private static void RegisterProviderSettingConverter(IEnumerable<Type> settingTypes)
        {
            var providerSettingConverter = new ProviderSettingConverter();
            foreach (var embeddedType in settingTypes)
            {
                AddTypeHandler(embeddedType, providerSettingConverter);
            }
        }

        private static void RegisterEmbeddedConverter()
        {
            RegisterEmbeddedConverter(typeof(IEmbeddedDocument).Assembly.ImplementationsOf<IEmbeddedDocument>());
        }

        private static void RegisterEmbeddedConverter(IEnumerable<Type> embeddedTypes)
        {
            var embeddedConverterDefinition = typeof(EmbeddedDocumentConverter<>).GetGenericTypeDefinition();
            var genericListDefinition = typeof(List<>).GetGenericTypeDefinition();

            foreach (var embeddedType in embeddedTypes)
            {
                var embeddedListType = genericListDefinition.MakeGenericType(embeddedType);

                RegisterEmbeddedConverter(embeddedType, embeddedConverterDefinition);
                RegisterEmbeddedConverter(embeddedListType, embeddedConverterDefinition);
            }
        }

        private static void AddTypeHandler(Type type, ITypeHandler handler)
        {
            SqlMapper.AddTypeHandler(type, handler);

            if (_registeringPluginTypes)
            {
                PluginTypes.Add(type);
            }
        }

        private static void RegisterEmbeddedConverter(Type embeddedType, Type embeddedConverterDefinition)
        {
            var embeddedConverterType = embeddedConverterDefinition.MakeGenericType(embeddedType);
            var converter = (ITypeHandler)Activator.CreateInstance(embeddedConverterType);

            AddTypeHandler(embeddedType, converter);
        }

        private static List<WorkFile> GetFilesForWork(IDatabase db, int workId)
        {
            var fileIds = db.Query<WorkFileWork>(new SqlBuilder(db.DatabaseType).Where<WorkFileWork>(l => l.WorkId == workId))
                .Select(l => l.WorkFileId)
                .ToList();

            if (fileIds.Count == 0)
            {
                return new List<WorkFile>();
            }

            return db.Query<WorkFile>(new SqlBuilder(db.DatabaseType).Where<WorkFile>(f => fileIds.Contains(f.Id))).ToList();
        }

        private static List<Work> GetWorksForFile(IDatabase db, WorkFile workFile)
        {
            var workIds = db.Query<WorkFileWork>(new SqlBuilder(db.DatabaseType).Where<WorkFileWork>(l => l.WorkFileId == workFile.Id))
                .Select(l => l.WorkId)
                .ToList();

            if (workIds.Count == 0)
            {
                return new List<Work>();
            }

            var builder = new SqlBuilder(db.DatabaseType)
                .LeftJoin<Work, WorkLink>((w, l) => w.Id == l.WorkId && l.SeriesId == workFile.SeriesId)
                .Where<Work>(w => workIds.Contains(w.Id));

            return db.QueryJoined<Work, WorkLink>(builder, WorkLink.Apply).ToList();
        }
    }
}
