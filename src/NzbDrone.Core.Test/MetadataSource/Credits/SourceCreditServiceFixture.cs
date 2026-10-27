using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Messaging;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.MetadataSource.Credits;
using NzbDrone.Core.MetadataSource.Gutter.Resource;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MetadataSource.Credits
{
    [TestFixture]
    public class SourceCreditServiceFixture : CoreTest<SourceCreditService>
    {
        private readonly string _appData = "/appdata".AsOsAgnostic();
        private List<SourceCredit> _stored;
        private Dictionary<string, byte[]> _files;

        private string IconFolder => Path.Combine(_appData, "SourceIcons");

        [SetUp]
        public void Setup()
        {
            _stored = new List<SourceCredit>();
            _files = new Dictionary<string, byte[]>();

            Mocker.GetMock<IAppFolderInfo>().SetupGet(s => s.AppDataFolder).Returns(_appData);

            Mocker.GetMock<ISourceCreditRepository>().Setup(s => s.All()).Returns(() => _stored.ToList());
            Mocker.GetMock<ISourceCreditRepository>().Setup(s => s.InsertMany(It.IsAny<IList<SourceCredit>>())).Callback<IList<SourceCredit>>(c =>
            {
                foreach (var credit in c)
                {
                    credit.Id = _stored.Count + 100;
                    _stored.Add(credit);
                }
            });
            Mocker.GetMock<ISourceCreditRepository>().Setup(s => s.DeleteMany(It.IsAny<IEnumerable<int>>())).Callback<IEnumerable<int>>(ids => _stored.RemoveAll(c => ids.Contains(c.Id)));

            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(It.IsAny<string>())).Returns<string>(p => _files.ContainsKey(p));
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetFileSize(It.IsAny<string>())).Returns<string>(p => _files[p].Length);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetFiles(IconFolder, false)).Returns(() => _files.Keys.ToList());
            Mocker.GetMock<IDiskProvider>().Setup(s => s.WriteAllBytes(It.IsAny<string>(), It.IsAny<byte[]>())).Callback<string, byte[]>((p, d) => _files[p] = d);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.MoveFile(It.IsAny<string>(), It.IsAny<string>(), true)).Callback<string, string, bool>((from, to, _) =>
            {
                _files[to] = _files[from];
                _files.Remove(from);
            });
            Mocker.GetMock<IDiskProvider>().Setup(s => s.DeleteFile(It.IsAny<string>())).Callback<string>(p => _files.Remove(p));
        }

        private void GivenSources(params SourceResource[] sources)
        {
            Mocker.GetMock<IGutterSourceProxy>().Setup(s => s.GetSources()).Returns(sources.ToList());
        }

        private void GivenIcon(string code, string extension, byte value = 1)
        {
            Mocker.GetMock<IGutterSourceProxy>()
                  .Setup(s => s.GetIcon($"/v1/sources/{code}/icon"))
                  .Returns(new SourceIcon(new[] { value }, extension));
        }

        private void GivenStored(string code, string title, int id)
        {
            _stored.Add(new SourceCredit { Id = id, Code = code, Title = title, Text = "old", Icon = $"/v1/sources/{code}/icon" });
        }

        private static SourceResource Source(string code, string title = null, string icon = "default") =>
            new SourceResource(code, title ?? code, $"Data from {code}.", icon == "default" ? $"/v1/sources/{code}/icon" : icon);

        private string IconFile(string code, string extension) => Path.Combine(IconFolder, code + extension);

        [Test]
        public void should_insert_new_sources_and_store_icons_on_disk()
        {
            GivenSources(Source("mangadex", "MangaDex"));
            GivenIcon("mangadex", ".svg");

            Subject.Execute(new RefreshSourceCreditsCommand());

            _stored.Should().ContainSingle().Which.Should().BeEquivalentTo(new { Code = "mangadex", Title = "MangaDex", Text = "Data from mangadex.", Icon = "/v1/sources/mangadex/icon" });
            _files.Keys.Should().Equal(IconFile("mangadex", ".svg"));
            Subject.GetIconPath("mangadex").Should().Be(IconFile("mangadex", ".svg"));
        }

        [Test]
        public void should_not_update_sources_it_just_inserted()
        {
            GivenSources(Source("mangadex"), Source("opentome"));

            Subject.Execute(new RefreshSourceCreditsCommand());

            Mocker.GetMock<ISourceCreditRepository>().Verify(v => v.UpdateMany(It.Is<IList<SourceCredit>>(c => c.Any())), Times.Never());
        }

        [Test]
        public void should_keep_stored_sources_when_fetch_times_out()
        {
            GivenStored("mangadex", "MangaDex", 1);
            Mocker.GetMock<IGutterSourceProxy>().Setup(s => s.GetSources()).Throws(new WebException("Http request timed out", WebExceptionStatus.Timeout));

            Subject.Execute(new RefreshSourceCreditsCommand());

            _stored.Should().ContainSingle();
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_continue_with_next_icon_when_icon_times_out()
        {
            GivenSources(Source("mangadex"), Source("opentome"));
            Mocker.GetMock<IGutterSourceProxy>().Setup(s => s.GetIcon("/v1/sources/mangadex/icon")).Throws(new WebException("Http request timed out", WebExceptionStatus.Timeout));
            GivenIcon("opentome", ".svg");

            Subject.Execute(new RefreshSourceCreditsCommand());

            _files.Keys.Should().Equal(IconFile("opentome", ".svg"));
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_continue_with_next_icon_when_writing_icon_fails()
        {
            GivenSources(Source("mangadex"), Source("opentome"));
            GivenIcon("mangadex", ".svg");
            GivenIcon("opentome", ".svg");
            Mocker.GetMock<IDiskProvider>().Setup(s => s.WriteAllBytes(IconFile("mangadex", ".svg") + ".partial", It.IsAny<byte[]>())).Throws(new IOException("disk full"));

            Subject.Execute(new RefreshSourceCreditsCommand());

            _files.Keys.Should().Equal(IconFile("opentome", ".svg"));
            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_continue_when_removed_source_icon_cannot_be_deleted()
        {
            GivenStored("oldsource", "Old", 2);
            _files[IconFile("oldsource", ".png")] = new byte[] { 1 };
            Mocker.GetMock<IDiskProvider>().Setup(s => s.DeleteFile(IconFile("oldsource", ".png"))).Throws(new UnauthorizedAccessException("locked"));
            GivenSources(Source("mangadex"));
            GivenIcon("mangadex", ".svg");

            Subject.Execute(new RefreshSourceCreditsCommand());

            _files.Should().ContainKey(IconFile("mangadex", ".svg"));
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_continue_when_icon_of_source_without_icon_cannot_be_deleted()
        {
            _files[IconFile("mangadex", ".svg")] = new byte[] { 9 };
            Mocker.GetMock<IDiskProvider>().Setup(s => s.DeleteFile(IconFile("mangadex", ".svg"))).Throws(new IOException("locked"));
            GivenSources(Source("mangadex", icon: null), Source("opentome"));
            GivenIcon("opentome", ".svg");

            Subject.Execute(new RefreshSourceCreditsCommand());

            _files.Should().ContainKey(IconFile("opentome", ".svg"));
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_remove_partial_icon_when_storing_fails()
        {
            GivenSources(Source("mangadex"));
            GivenIcon("mangadex", ".svg");
            Mocker.GetMock<IDiskProvider>().Setup(s => s.MoveFile(It.IsAny<string>(), It.IsAny<string>(), true)).Throws(new IOException("disk full"));

            Subject.Execute(new RefreshSourceCreditsCommand());

            _files.Should().BeEmpty();
            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_update_changed_sources()
        {
            GivenStored("mangadex", "Old", 7);
            GivenSources(Source("mangadex", "MangaDex"));

            Subject.Execute(new RefreshSourceCreditsCommand());

            Mocker.GetMock<ISourceCreditRepository>().Verify(v => v.UpdateMany(It.Is<IList<SourceCredit>>(c => c.Single().Id == 7 && c.Single().Title == "MangaDex" && c.Single().Text == "Data from mangadex.")), Times.Once());
            Mocker.GetMock<ISourceCreditRepository>().Verify(v => v.InsertMany(It.Is<IList<SourceCredit>>(c => c.Any())), Times.Never());
        }

        [Test]
        public void should_delete_sources_and_icons_gutter_no_longer_lists()
        {
            GivenStored("mangadex", "MangaDex", 1);
            GivenStored("oldsource", "Old", 2);
            _files[IconFile("oldsource", ".png")] = new byte[] { 1 };
            GivenSources(Source("mangadex"));

            Subject.Execute(new RefreshSourceCreditsCommand());

            _stored.Select(c => c.Code).Should().Equal("mangadex");
            _files.Should().NotContainKey(IconFile("oldsource", ".png"));
        }

        [Test]
        public void should_keep_stored_sources_when_fetch_fails()
        {
            GivenStored("mangadex", "MangaDex", 1);
            Mocker.GetMock<IGutterSourceProxy>().Setup(s => s.GetSources()).Throws(new HttpRequestException("down"));

            Subject.Execute(new RefreshSourceCreditsCommand());

            _stored.Should().ContainSingle();
            Mocker.GetMock<ISourceCreditRepository>().Verify(v => v.DeleteMany(It.Is<IEnumerable<int>>(ids => ids.Any())), Times.Never());
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_keep_stored_sources_when_list_is_empty()
        {
            GivenStored("mangadex", "MangaDex", 1);
            GivenSources();

            Subject.Execute(new RefreshSourceCreditsCommand());

            _stored.Should().ContainSingle();
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_keep_old_icon_when_icon_fetch_fails()
        {
            GivenStored("mangadex", "MangaDex", 1);
            _files[IconFile("mangadex", ".svg")] = new byte[] { 9 };
            GivenSources(Source("mangadex"));
            Mocker.GetMock<IGutterSourceProxy>().Setup(s => s.GetIcon(It.IsAny<string>())).Throws(new HttpRequestException("down"));

            Subject.Execute(new RefreshSourceCreditsCommand());

            _files[IconFile("mangadex", ".svg")].Should().Equal(9);
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_keep_old_icon_when_icon_is_dropped()
        {
            GivenStored("mangadex", "MangaDex", 1);
            _files[IconFile("mangadex", ".svg")] = new byte[] { 9 };
            GivenSources(Source("mangadex"));

            Subject.Execute(new RefreshSourceCreditsCommand());

            _files[IconFile("mangadex", ".svg")].Should().Equal(9);
        }

        [Test]
        public void should_replace_icon_with_other_type()
        {
            _files[IconFile("mangadex", ".svg")] = new byte[] { 9 };
            GivenSources(Source("mangadex"));
            GivenIcon("mangadex", ".png", 2);

            Subject.Execute(new RefreshSourceCreditsCommand());

            _files.Keys.Should().Equal(IconFile("mangadex", ".png"));
            _files[IconFile("mangadex", ".png")].Should().Equal(2);
        }

        [Test]
        public void should_remove_icon_when_source_has_none()
        {
            _files[IconFile("mangadex", ".svg")] = new byte[] { 9 };
            GivenSources(Source("mangadex", icon: null));

            Subject.Execute(new RefreshSourceCreditsCommand());

            _files.Should().BeEmpty();
            Subject.GetIconPath("mangadex").Should().BeNull();
        }

        [TestCase("../evil")]
        [TestCase("a/b")]
        [TestCase("")]
        [TestCase(null)]
        public void should_skip_sources_with_unsafe_code(string code)
        {
            GivenSources(Source(code), Source("mangadex"));

            Subject.Execute(new RefreshSourceCreditsCommand());

            _stored.Select(c => c.Code).Should().Equal("mangadex");
            Mocker.GetMock<IGutterSourceProxy>().Verify(v => v.GetIcon(It.Is<string>(p => p != "/v1/sources/mangadex/icon")), Times.Never());
        }

        [Test]
        public void should_serve_newest_icon_when_old_format_could_not_be_deleted()
        {
            _files[IconFile("mangadex", ".svg")] = new byte[] { 9 };
            _files[IconFile("mangadex", ".png")] = new byte[] { 2 };
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileGetLastWrite(IconFile("mangadex", ".svg"))).Returns(new DateTime(2026, 1, 1));
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileGetLastWrite(IconFile("mangadex", ".png"))).Returns(new DateTime(2026, 2, 1));

            Subject.GetIconPath("mangadex").Should().Be(IconFile("mangadex", ".png"));
        }

        [Test]
        public void should_not_find_empty_icon()
        {
            _files[IconFile("mangadex", ".svg")] = new byte[0];

            Subject.GetIconPath("mangadex").Should().BeNull();
        }

        [TestCase("../evil")]
        [TestCase("unknown")]
        [TestCase(null)]
        public void should_not_find_icon_for_unknown_code(string code)
        {
            Subject.GetIconPath(code).Should().BeNull();
        }

        [Test]
        public void should_refresh_once_at_startup()
        {
            Subject.Handle(new ApplicationStartedEvent());

            Mocker.GetMock<IManageCommandQueue>().Verify(v => v.Push(It.IsAny<RefreshSourceCreditsCommand>(), It.IsAny<CommandPriority>(), It.IsAny<CommandTrigger>()), Times.Once());
        }

        [Test]
        public void should_push_startup_refresh_after_command_queue_is_restored()
        {
            var handle = typeof(SourceCreditService).GetMethod(nameof(SourceCreditService.Handle), new[] { typeof(ApplicationStartedEvent) });

            handle.GetCustomAttribute<EventHandleOrderAttribute>().EventHandleOrder.Should().Be(EventHandleOrder.Last);
        }
    }
}
