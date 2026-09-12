using System;
using System.Collections.Generic;
using FluentAssertions;
using NuGet.Versioning;
using NUnit.Framework;
using NzbDrone.Core.Plugins;
using NzbDrone.Core.Plugins.Sources;
using NzbDrone.Core.Plugins.Sources.GitHub;
using NzbDrone.Core.Plugins.Sources.NuGet;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.PluginTests
{
    [TestFixture]
    public class PluginUpdateDecisionFixture : CoreTest
    {
        private const string GitHubKey = "api.github.com/owner/repo";
        private const string NuGetKey = "https://api.nuget.org/v3/index.json|ocularr.plugin.test";

        private static readonly DateTime Day1 = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime Day2 = Day1.AddDays(1);

        private IPluginSource GitHub => Mocker.Resolve<GitHubPluginSource>();
        private IPluginSource NuGet => Mocker.Resolve<NuGetPluginSource>();

        private static InstalledPlugin Installed(string version, long? assetId = 1, string digest = "sha256:aa", DateTime? updated = null, string channel = null, string sourceKey = GitHubKey, bool matches = true, List<string> rejected = null)
        {
            return new InstalledPlugin
            {
                Receipt = new PluginReceipt
                {
                    SourceKey = sourceKey,
                    Channel = channel,
                    Version = version,
                    AssetId = assetId,
                    Digest = digest,
                    AssetUpdatedAt = updated ?? Day1,
                    Rejected = rejected ?? new List<string>()
                },
                MatchesReceipt = matches,
                FileVersion = NuGetVersion.Parse(version)
            };
        }

        private static InstalledPlugin Manual(string fileVersion)
        {
            return new InstalledPlugin { FileVersion = fileVersion == null ? null : NuGetVersion.Parse(fileVersion) };
        }

        private static RemotePlugin Latest(string version, long? assetId = 1, string sha256 = "aa", DateTime? updated = null, string tree = null, string sourceKey = GitHubKey, string artifact = null)
        {
            return new RemotePlugin
            {
                Version = NuGetVersion.Parse(version),
                AssetId = assetId,
                Sha256 = sha256,
                AssetUpdatedAt = updated ?? Day1,
                Tree = tree,
                SourceKey = sourceKey,
                ArtifactKey = artifact
            };
        }

        [Test]
        public void should_offer_newer_version_as_upgrade()
        {
            GitHub.Evaluate(Installed("1.0.0"), Latest("1.1.0")).Kind.Should().Be(PluginUpdateKind.Upgrade);
        }

        [Test]
        public void should_never_downgrade()
        {
            GitHub.Evaluate(Installed("2.0.0"), Latest("1.9.0")).Kind.Should().Be(PluginUpdateKind.None);
        }

        [Test]
        public void should_be_up_to_date_with_same_artifact()
        {
            GitHub.Evaluate(Installed("1.0.0"), Latest("1.0.0")).Kind.Should().Be(PluginUpdateKind.None);
        }

        [Test]
        public void should_detect_rebuild_by_digest_without_new_publish_date()
        {
            var decision = GitHub.Evaluate(Installed("1.0.0"), Latest("1.0.0", sha256: "bb"));

            decision.Kind.Should().Be(PluginUpdateKind.Rebuild);
            decision.CanAutoInstall.Should().BeTrue();
        }

        [Test]
        public void should_not_reinstall_same_bytes_from_recreated_release()
        {
            GitHub.Evaluate(Installed("1.0.0", assetId: 1), Latest("1.0.0", assetId: 2, updated: Day2)).Kind.Should().Be(PluginUpdateKind.None);
        }

        [Test]
        public void should_detect_reuploaded_asset_without_digest()
        {
            GitHub.Evaluate(Installed("1.0.0", digest: null), Latest("1.0.0", assetId: 2, sha256: null, updated: Day2)).Kind.Should().Be(PluginUpdateKind.Rebuild);
        }

        [Test]
        public void should_not_treat_older_asset_without_digest_as_rebuild()
        {
            GitHub.Evaluate(Installed("1.0.0", digest: null, updated: Day2), Latest("1.0.0", assetId: 2, sha256: null, updated: Day1)).Kind.Should().Be(PluginUpdateKind.None);
        }

        [Test]
        public void should_not_treat_same_asset_without_digests_as_rebuild()
        {
            GitHub.Evaluate(Installed("1.0.0", digest: null), Latest("1.0.0", sha256: null, updated: Day2)).Kind.Should().Be(PluginUpdateKind.None);
        }

        [Test]
        public void should_offer_branch_change_as_switch_only()
        {
            var decision = GitHub.Evaluate(Installed("3.0.0"), Latest("2.0.0", tree: "develop"));

            decision.Kind.Should().Be(PluginUpdateKind.Switch);
            decision.IsAvailable.Should().BeTrue();
            decision.CanAutoInstall.Should().BeFalse();
        }

        [Test]
        public void should_offer_source_change_as_switch_even_when_files_changed()
        {
            GitHub.Evaluate(Installed("1.0.0", matches: false), Latest("2.0.0", sourceKey: "api.github.com/other/repo")).Kind.Should().Be(PluginUpdateKind.Switch);
        }

        [Test]
        public void should_compare_file_version_when_files_do_not_match_receipt()
        {
            var installed = Installed("1.0.0", matches: false);
            installed.FileVersion = NuGetVersion.Parse("1.5.0");

            GitHub.Evaluate(installed, Latest("1.1.0")).Kind.Should().Be(PluginUpdateKind.None);
            GitHub.Evaluate(installed, Latest("1.6.0")).Kind.Should().Be(PluginUpdateKind.Upgrade);
        }

        [Test]
        public void should_report_unknown_for_same_version_without_receipt()
        {
            var decision = GitHub.Evaluate(Manual("1.0.0"), Latest("1.0.0"));

            decision.Kind.Should().Be(PluginUpdateKind.Unknown);
            decision.IsAvailable.Should().BeFalse();
        }

        [Test]
        public void should_report_unknown_without_any_version()
        {
            GitHub.Evaluate(Manual(null), Latest("1.0.0")).Kind.Should().Be(PluginUpdateKind.Unknown);
        }

        [TestCase("2.1.1-master+abc123")]
        [TestCase("2.1.1-main")]
        [TestCase("2.1.1-Master")]
        public void should_treat_default_branch_build_without_receipt_as_release(string fileVersion)
        {
            GitHub.Evaluate(Manual(fileVersion), Latest("2.1.1")).Kind.Should().Be(PluginUpdateKind.Unknown);
            GitHub.Evaluate(Manual(fileVersion), Latest("2.1.2")).Kind.Should().Be(PluginUpdateKind.Upgrade);
        }

        [Test]
        public void should_keep_feature_branch_build_as_prerelease()
        {
            GitHub.Evaluate(Manual("2.1.1-develop+abc123"), Latest("2.1.1")).Kind.Should().Be(PluginUpdateKind.Upgrade);
        }

        [Test]
        public void should_not_offer_rolled_back_release()
        {
            var installed = Installed("1.0.0", rejected: new List<string> { "bad" });

            GitHub.Evaluate(installed, Latest("2.0.0", artifact: "bad")).Kind.Should().Be(PluginUpdateKind.None);
            GitHub.Evaluate(installed, Latest("2.0.1", artifact: "good")).Kind.Should().Be(PluginUpdateKind.Upgrade);
        }

        [Test]
        public void should_not_auto_install_stale_or_incomplete_results()
        {
            var stale = Latest("2.0.0");
            stale.IsStale = true;
            var incomplete = Latest("2.0.0");
            incomplete.IsIncomplete = true;

            GitHub.Evaluate(Installed("1.0.0"), stale).CanAutoInstall.Should().BeFalse();
            GitHub.Evaluate(Installed("1.0.0"), incomplete).CanAutoInstall.Should().BeFalse();
            GitHub.Evaluate(Installed("1.0.0"), stale).IsAvailable.Should().BeTrue();
        }

        [Test]
        public void should_report_none_without_release()
        {
            GitHub.Evaluate(Installed("1.0.0"), null).Kind.Should().Be(PluginUpdateKind.None);
        }

        [TestCase("1.0.0", "1.0.1", PluginUpdateKind.Upgrade)]
        [TestCase("1.0.0-alpha.2", "1.0.0-alpha.10", PluginUpdateKind.Upgrade)]
        [TestCase("1.0.0-beta.1", "1.0.0", PluginUpdateKind.Upgrade)]
        [TestCase("1.0.0", "1.0.0-rc.1", PluginUpdateKind.None)]
        [TestCase("1.0", "1.0.0.0", PluginUpdateKind.None)]
        [TestCase("1.0.0+abc", "1.0.0+def", PluginUpdateKind.None)]
        [TestCase("1.2.3.4", "1.2.3.5", PluginUpdateKind.Upgrade)]
        [TestCase("1.0.0-main", "1.0.0", PluginUpdateKind.Upgrade)]
        public void should_compare_nuget_versions_by_nuget_rules(string installed, string latest, PluginUpdateKind expected)
        {
            NuGet.Evaluate(Installed(installed, sourceKey: NuGetKey), Latest(latest, sha256: "bb", sourceKey: NuGetKey)).Kind.Should().Be(expected);
        }

        [Test]
        public void should_offer_nuget_feed_change_as_switch()
        {
            NuGet.Evaluate(Installed("1.0.0", sourceKey: NuGetKey), Latest("1.0.0", sourceKey: "https://other/v3/index.json|ocularr.plugin.test")).Kind.Should().Be(PluginUpdateKind.Switch);
        }

        [Test]
        public void should_treat_feed_query_change_as_switch()
        {
            var first = PluginReleaseRules.GetEndpointKey("https://host/v3/index.json?feed=first") + "|plugin";
            var second = PluginReleaseRules.GetEndpointKey("https://host/v3/index.json?feed=second") + "|plugin";

            NuGet.Evaluate(Installed("1.0.0", sourceKey: first), Latest("2.0.0", sourceKey: second)).Kind.Should().Be(PluginUpdateKind.Switch);
        }

        [Test]
        public void should_treat_feed_path_case_change_as_switch()
        {
            NuGet.Evaluate(Installed("1.0.0", sourceKey: "https://host/Feed/index.json|plugin"), Latest("2.0.0", sourceKey: "https://host/feed/index.json|plugin")).Kind.Should().Be(PluginUpdateKind.Switch);
        }

        [Test]
        public void should_not_auto_install_update_of_plugin_without_receipt()
        {
            var decision = GitHub.Evaluate(Manual("1.0.0-develop"), Latest("1.0.0"));

            decision.Kind.Should().Be(PluginUpdateKind.Upgrade);
            decision.IsAvailable.Should().BeTrue();
            decision.CanAutoInstall.Should().BeFalse();
        }
    }
}
