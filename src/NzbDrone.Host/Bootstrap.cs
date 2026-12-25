using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Security;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using DryIoc;
using DryIoc.Microsoft.DependencyInjection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.WindowsServices;
using Microsoft.Extensions.Logging;
using NLog;
using NzbDrone.Common.Composition;
using NzbDrone.Common.Composition.Extensions;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Exceptions;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Common.Instrumentation;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Common.Options;
using NzbDrone.Common.Reflection;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Datastore.Extensions;
using Ocularr.Http.ClientSchema;
using LogLevel = Microsoft.Extensions.Logging.LogLevel;

using PostgresOptions = NzbDrone.Core.Datastore.PostgresOptions;

namespace NzbDrone.Host
{
    public static class Bootstrap
    {
        private static readonly Logger Logger = NzbDroneLogger.GetLogger(typeof(Bootstrap));

        public static readonly List<string> ASSEMBLIES = new()
        {
            "Ocularr.Host",
            "Ocularr.Core",
            "Ocularr.SignalR",
            "Ocularr.Api.V1",
            "Ocularr.Http"
        };

        public static void Start(string[] args, Action<IHostBuilder> trayCallback = null)
        {
            try
            {
                Logger.Info("Starting Ocularr - {0} - Version {1}",
                            Environment.ProcessPath,
                            Assembly.GetExecutingAssembly().GetName().Version);

                var startupContext = new StartupContext(args);
                Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

                var appMode = GetApplicationMode(startupContext);
                var config = GetConfiguration(startupContext);

                if (appMode is not (ApplicationModes.Interactive or ApplicationModes.Service))
                {
                    RunUtilityMode(appMode, startupContext, config);
                    return;
                }

                RunHostUntilShutdown(args, startupContext, appMode, trayCallback);

                Logger.Info("Ocularr has shut down completely");
            }
            catch (InvalidConfigFileException ex)
            {
                throw new OcularrStartupException(ex);
            }
            catch (TerminateApplicationException e)
            {
                Logger.Info(e.Message);
                LogManager.Configuration = null;
            }
        }

        private static void RunUtilityMode(ApplicationModes appMode, StartupContext startupContext, IConfiguration config)
        {
            Logger.Debug("Utility mode: {0}", appMode);

            new HostBuilder()
                .UseServiceProviderFactory(new DryIocServiceProviderFactory(new Container(rules => rules.WithNzbDroneRules())))
                .ConfigureContainer<IContainer>(c =>
                {
                    c.AutoAddServices(ASSEMBLIES)
                        .AddNzbDroneLogger()
                        .AddDatabase()
                        .AddStartupContext(startupContext)
                        .Resolve<UtilityModeRouter>()
                        .Route(appMode);

                    if (config.GetValue(nameof(ConfigFileProvider.LogDbEnabled), true))
                    {
                        c.AddLogDatabase();
                    }
                    else
                    {
                        c.AddDummyLogDatabase();
                    }
                })
                .ConfigureServices(services =>
                {
                    services.Configure<PostgresOptions>(config.GetSection("Ocularr:Postgres"));
                    services.Configure<AppOptions>(config.GetSection("Ocularr:App"));
                    services.Configure<AuthOptions>(config.GetSection("Ocularr:Auth"));
                    services.Configure<ServerOptions>(config.GetSection("Ocularr:Server"));
                    services.Configure<LogOptions>(config.GetSection("Ocularr:Log"));
                    services.Configure<UpdateOptions>(config.GetSection("Ocularr:Update"));
                })
                .Build();
        }

        private static void RunHostUntilShutdown(string[] args, StartupContext startupContext, ApplicationModes appMode, Action<IHostBuilder> trayCallback)
        {
            Logger.Debug("Starting in {0} mode", trayCallback != null ? "Tray" : appMode.ToString());

            bool shouldRestart;
            do
            {
                PluginActivator.ActivatePending(new AppFolderInfo(startupContext).GetPluginPath());

                var success = RunHost(args, startupContext, trayCallback, true, out var pluginRefs, out shouldRestart);

                if (!success)
                {
                    ClearPluginTypes();

                    if (!PluginLoader.UnloadPlugins(pluginRefs))
                    {
                        Logger.Debug("Plugins could not be fully unloaded");
                    }

                    RunHost(args, startupContext, trayCallback, false, out _, out shouldRestart);
                }

                if (shouldRestart)
                {
                    Logger.Info("Application restart requested, reinitializing host");
                    startupContext.Flags.Add(StartupContext.NO_BROWSER);
                    ClearPluginTypes();
                    NzbDroneLogger.ResetAllTargets(startupContext, false, true);

                    if (!PluginLoader.UnloadPlugins(pluginRefs))
                    {
                        Logger.Warn("Plugins could not be fully unloaded before applying plugin changes");
                    }

                    Thread.Sleep(1000);
                }
            }
            while (shouldRestart);
        }

        private static void ClearPluginTypes()
        {
            ReflectionExtensions.SetCurrentAssemblies(Enumerable.Empty<Assembly>());
            TableMapping.RegisterPluginTypes();
            SchemaBuilder.ClearMappings();
        }

        private static bool RunHost(string[] args, StartupContext startupContext, Action<IHostBuilder> trayCallback, bool usePlugins, out List<WeakReference> pluginRefs, out bool shouldRestart)
        {
            shouldRestart = false;
            pluginRefs = new List<WeakReference>();

            try
            {
                var builder = CreateConsoleHostBuilder(args, startupContext, usePlugins, out pluginRefs);
                trayCallback?.Invoke(builder);

                using var host = builder.Build();
                shouldRestart = RunWithRestartCheck(host);
            }
            catch (Exception e) when (usePlugins && e is not TerminateApplicationException)
            {
                Logger.Warn(e, "Error starting with plugins enabled");

                return false;
            }

            return true;
        }

        public static IHostBuilder CreateConsoleHostBuilder(string[] args, StartupContext context, bool usePlugins, out List<WeakReference> pluginRefs)
        {
            var config = GetConfiguration(context);

            var bindAddress = config.GetValue<string>($"Ocularr:Server:{nameof(ServerOptions.BindAddress)}") ?? config.GetValue(nameof(ConfigFileProvider.BindAddress), "*");
            var port = config.GetValue<int?>($"Ocularr:Server:{nameof(ServerOptions.Port)}") ?? config.GetValue(nameof(ConfigFileProvider.Port), 8484);
            var sslPort = config.GetValue<int?>($"Ocularr:Server:{nameof(ServerOptions.SslPort)}") ?? config.GetValue(nameof(ConfigFileProvider.SslPort), 9898);
            var enableSsl = config.GetValue<bool?>($"Ocularr:Server:{nameof(ServerOptions.EnableSsl)}") ?? config.GetValue(nameof(ConfigFileProvider.EnableSsl), false);
            var sslCertPath = config.GetValue<string>($"Ocularr:Server:{nameof(ServerOptions.SslCertPath)}") ?? config.GetValue<string>(nameof(ConfigFileProvider.SslCertPath));
            var sslKeyPath = config.GetValue<string>($"Ocularr:Server:{nameof(ServerOptions.SslKeyPath)}") ?? config.GetValue<string>(nameof(ConfigFileProvider.SslKeyPath));
            var sslCertPassword = config.GetValue<string>($"Ocularr:Server:{nameof(ServerOptions.SslCertPassword)}") ?? config.GetValue<string>(nameof(ConfigFileProvider.SslCertPassword));
            var logDbEnabled = config.GetValue<bool?>($"Ocularr:Log:{nameof(LogOptions.DbEnabled)}") ?? config.GetValue(nameof(ConfigFileProvider.LogDbEnabled), true);

            var urls = new List<string> { BuildUrl("http", bindAddress, port) };

            if (enableSsl && sslCertPath.IsNotNullOrWhiteSpace())
            {
                urls.Add(BuildUrl("https", bindAddress, sslPort));
            }

            var assemblies = AssemblyLoader.Load(ASSEMBLIES);
            var pluginsLoaded = usePlugins;
            pluginRefs = new List<WeakReference>();

            if (usePlugins)
            {
                var (plugins, refs, allLoaded) = PluginLoader.LoadPlugins(new AppFolderInfo(context).GetPluginAssemblies());

                pluginRefs = refs;
                pluginsLoaded = allLoaded;
                assemblies = assemblies.Concat(plugins.Where(x => x != null)).ToList();
            }

            ReflectionExtensions.SetCurrentAssemblies(assemblies.Where(a => a.GetName().Name.StartsWith("Ocularr.Plugin.", StringComparison.Ordinal)));
            TableMapping.RegisterPluginTypes();

            return new HostBuilder()
                .UseContentRoot(Directory.GetCurrentDirectory())
                .UseServiceProviderFactory(new DryIocServiceProviderFactory(new Container(rules => rules.WithNzbDroneRules())))
                .ConfigureLogging(logging =>
                {
                    logging.AddFilter("Microsoft.AspNetCore.Diagnostics.ExceptionHandlerMiddleware", LogLevel.None);
                })
                .ConfigureContainer<IContainer>(c =>
                {
                    c.AutoAddServices(assemblies)
                        .SetPluginStatus(pluginsLoaded)
                        .AddNzbDroneLogger()
                        .AddDatabase()
                        .AddStartupContext(context);

                    if (logDbEnabled)
                    {
                        c.AddLogDatabase();
                    }
                    else
                    {
                        c.AddDummyLogDatabase();
                    }
                })
                .ConfigureServices(services =>
                {
                    services.Configure<PostgresOptions>(config.GetSection("Ocularr:Postgres"));
                    services.Configure<AppOptions>(config.GetSection("Ocularr:App"));
                    services.Configure<AuthOptions>(config.GetSection("Ocularr:Auth"));
                    services.Configure<ServerOptions>(config.GetSection("Ocularr:Server"));
                    services.Configure<LogOptions>(config.GetSection("Ocularr:Log"));
                    services.Configure<UpdateOptions>(config.GetSection("Ocularr:Update"));
                })
                .ConfigureWebHost(builder =>
                {
                    builder.UseConfiguration(config);
                    builder.UseUrls(urls.ToArray());
                    builder.UseKestrel(options =>
                    {
                        if (enableSsl && sslCertPath.IsNotNullOrWhiteSpace())
                        {
                            options.ConfigureHttpsDefaults(configureOptions =>
                            {
                                var sslContext = ValidateSslCertificate(sslCertPath, sslKeyPath, sslCertPassword);

                                configureOptions.ServerCertificate = sslContext.TargetCertificate;
                                configureOptions.OnAuthenticate = (_, authOptions) =>
                                {
                                    authOptions.ServerCertificateContext = sslContext;
                                };
                            });
                        }
                    });
                    builder.ConfigureKestrel(serverOptions =>
                    {
                        serverOptions.AllowSynchronousIO = false;
                        serverOptions.Limits.MaxRequestBodySize = null;
                    });
                    builder.UseStartup<Startup>();
                });
        }

        public static ApplicationModes GetApplicationMode(IStartupContext startupContext)
        {
            if (startupContext.Help)
            {
                return ApplicationModes.Help;
            }

            if (OsInfo.IsWindows && startupContext.RegisterUrl)
            {
                return ApplicationModes.RegisterUrl;
            }

            if (OsInfo.IsWindows && startupContext.InstallService)
            {
                return ApplicationModes.InstallService;
            }

            if (OsInfo.IsWindows && startupContext.UninstallService)
            {
                return ApplicationModes.UninstallService;
            }

            // IsWindowsService can throw sometimes, so wrap it
            var isWindowsService = false;
            try
            {
                isWindowsService = WindowsServiceHelpers.IsWindowsService();
            }
            catch (Exception e)
            {
                Logger.Error(e, "Failed to get service status");
            }

            if (OsInfo.IsWindows && isWindowsService)
            {
                return ApplicationModes.Service;
            }

            return ApplicationModes.Interactive;
        }

        private static IConfiguration GetConfiguration(StartupContext context)
        {
            var appFolder = new AppFolderInfo(context);
            var configPath = appFolder.GetConfigPath();

            try
            {
                return new ConfigurationBuilder()
                    .AddXmlFile(configPath, optional: true, reloadOnChange: false)
                    .AddInMemoryCollection(new List<KeyValuePair<string, string>> { new("dataProtectionFolder", appFolder.GetDataProtectionPath()) })
                    .AddEnvironmentVariables()
                    .Build();
            }
            catch (InvalidDataException ex)
            {
                Logger.Error(ex, ex.Message);

                throw new InvalidConfigFileException($"{configPath} is corrupt or invalid. Please delete the config file and Ocularr will recreate it.", ex);
            }
        }

        private static string BuildUrl(string scheme, string bindAddress, int port)
        {
            return $"{scheme}://{bindAddress}:{port}";
        }

        private static SslStreamCertificateContext ValidateSslCertificate(string cert, string key, string password)
        {
            try
            {
                return SslCertificateLoader.LoadCertificateContext(cert, key, password);
            }
            catch (CryptographicException ex)
            {
                if (ex.HResult == 0x2 || ex.HResult == 0x2006D080)
                {
                    throw new OcularrStartupException(ex,
                        $"The SSL certificate file {cert} does not exist");
                }

                throw new OcularrStartupException(ex);
            }
            catch (Exception ex)
            {
                throw new OcularrStartupException(ex);
            }
        }

        private static bool RunWithRestartCheck(IHost host)
        {
            var shouldRestart = false;

            var lifetime = host.Services.GetRequiredService<IHostApplicationLifetime>();
            lifetime.ApplicationStopped.Register(() =>
            {
                var runtimeInfo = host.Services.GetRequiredService<IRuntimeInfo>();
                shouldRestart = runtimeInfo.RestartPending;
            });

            host.Run();
            return shouldRestart;
        }
    }
}
