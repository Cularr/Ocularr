using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Extras.Metadata;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Identification
{
    [TestFixture]
    public class EvidenceConsumerServiceFixture : CoreTest<EvidenceConsumerService>
    {
        private LocalWorkEvidence _file;
        private List<IMetadata> _enabled;

        [SetUp]
        public void Setup()
        {
            _file = new LocalWorkEvidence { Path = "/downloads/Series Title v03.cbz", Volume = 3, Sources = EvidenceSources.FileName };
            _file.Links.Add(new ExternalLink { Name = "Metron", ExternalId = "1" });
            _enabled = new List<IMetadata>();

            Mocker.GetMock<IMetadataFactory>().Setup(s => s.Enabled()).Returns(() => _enabled);
        }

        private Mock<IMetadataEvidence> GivenConsumer(int id, Func<LocalWorkEvidence, EvidenceContext, LocalWorkEvidence> evidence)
        {
            var consumer = new Mock<IMetadata>();
            consumer.SetupGet(c => c.Definition).Returns(new MetadataDefinition { Id = id, Name = $"Consumer {id}" });
            consumer.SetupGet(c => c.Name).Returns($"Consumer {id}");

            var evidenceConsumer = consumer.As<IMetadataEvidence>();
            evidenceConsumer.Setup(c => c.Evidence(It.IsAny<LocalWorkEvidence>(), It.IsAny<EvidenceContext>())).Returns(evidence);

            _enabled.Add(consumer.Object);

            return evidenceConsumer;
        }

        private static LocalWorkEvidence Volume12WithOtherLink(LocalWorkEvidence evidence, EvidenceContext context)
        {
            evidence.Volume = 12;
            evidence.Links = new List<ExternalLink> { new ExternalLink { Name = "Metron", ExternalId = "2" } };

            return evidence;
        }

        private LocalSeriesGroup Group(IdentificationDecision decision, double workDistance = 0)
        {
            var distance = new Distance();
            distance.Add("works", workDistance);

            return new LocalSeriesGroup("key", new List<LocalWorkEvidence> { _file })
            {
                Decision = decision,
                WorkDistances = new Dictionary<string, Distance> { { _file.Path, distance } }
            };
        }

        [Test]
        public void should_use_evidence_returned_by_consumer()
        {
            GivenConsumer(1, Volume12WithOtherLink);

            var result = Subject.Read(new List<LocalWorkEvidence> { _file }, EvidencePurpose.NewDownload).Single();

            result.Volume.Should().Be(12);
            result.Links.Should().ContainSingle().Which.ExternalId.Should().Be("2");
            result.Sources.Should().HaveFlag(EvidenceSources.Consumer);
        }

        [Test]
        public void should_keep_evidence_when_consumer_returns_null()
        {
            GivenConsumer(1, (_, _) => null);

            Subject.Read(new List<LocalWorkEvidence> { _file }, EvidencePurpose.NewDownload).Single().Should().BeSameAs(_file);
        }

        [Test]
        public void should_keep_evidence_when_consumer_changes_it_and_throws()
        {
            GivenConsumer(1, (e, _) =>
            {
                e.Volume = 12;
                e.Links.Clear();
                throw new InvalidOperationException("lookup failed");
            });

            var result = Subject.Read(new List<LocalWorkEvidence> { _file }, EvidencePurpose.NewDownload).Single();

            result.Should().BeSameAs(_file);
            _file.Volume.Should().Be(3);
            _file.Links.Should().ContainSingle();
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_not_mark_unchanged_evidence_as_consumer_evidence()
        {
            GivenConsumer(1, (e, _) => e);

            Subject.Read(new List<LocalWorkEvidence> { _file }, EvidencePurpose.NewDownload).Single().Sources.Should().NotHaveFlag(EvidenceSources.Consumer);
        }

        [Test]
        public void should_ignore_metadata_consumers_without_evidence()
        {
            var plain = new Mock<IMetadata>();
            plain.SetupGet(c => c.Definition).Returns(new MetadataDefinition { Id = 1 });
            _enabled.Add(plain.Object);

            Subject.Read(new List<LocalWorkEvidence> { _file }, EvidencePurpose.NewDownload).Single().Should().BeSameAs(_file);
        }

        [Test]
        public void should_pass_result_of_first_consumer_to_second_in_definition_order()
        {
            int? seen = null;
            GivenConsumer(2, (e, _) =>
            {
                seen = e.Volume;
                return e;
            });
            GivenConsumer(1, Volume12WithOtherLink);

            Subject.Read(new List<LocalWorkEvidence> { _file }, EvidencePurpose.NewDownload);

            seen.Should().Be(12);
        }

        [Test]
        public void should_pass_read_stage_and_purpose()
        {
            var consumer = GivenConsumer(1, (e, _) => e);

            Subject.Read(new List<LocalWorkEvidence> { _file }, EvidencePurpose.Browse);

            consumer.Verify(c => c.Evidence(It.IsAny<LocalWorkEvidence>(), It.Is<EvidenceContext>(x => x.Stage == EvidenceStage.Read && x.Purpose == EvidencePurpose.Browse)), Times.Once());
        }

        [Test]
        public void should_keep_file_path()
        {
            GivenConsumer(1, (e, _) =>
            {
                e.Path = "/elsewhere.cbz";
                e.Volume = 12;
                return e;
            });

            Subject.Read(new List<LocalWorkEvidence> { _file }, EvidencePurpose.NewDownload).Single().Path.Should().Be(_file.Path);
        }

        [TestCase(IdentificationDecision.NeedsReview, 0)]
        [TestCase(IdentificationDecision.Unknown, 0)]
        [TestCase(IdentificationDecision.Automatic, 0.9)]
        public void should_recheck_files_with_weak_match(IdentificationDecision decision, double workDistance)
        {
            var group = Group(decision, workDistance);
            var consumer = GivenConsumer(1, Volume12WithOtherLink);

            Subject.Recheck(group, EvidencePurpose.NewDownload).Should().BeTrue();

            group.Files.Single().Volume.Should().Be(12);
            consumer.Verify(c => c.Evidence(It.IsAny<LocalWorkEvidence>(), It.Is<EvidenceContext>(x => x.Stage == EvidenceStage.Recheck && x.Group == group)), Times.Once());
        }

        [Test]
        public void should_not_recheck_strong_match()
        {
            var group = Group(IdentificationDecision.Automatic);
            var consumer = GivenConsumer(1, Volume12WithOtherLink);

            Subject.Recheck(group, EvidencePurpose.NewDownload).Should().BeFalse();

            consumer.Verify(c => c.Evidence(It.IsAny<LocalWorkEvidence>(), It.IsAny<EvidenceContext>()), Times.Never());
        }

        [Test]
        public void should_report_no_change_when_recheck_changes_nothing()
        {
            GivenConsumer(1, (e, _) => e);

            Subject.Recheck(Group(IdentificationDecision.NeedsReview), EvidencePurpose.NewDownload).Should().BeFalse();
        }

        [Test]
        public void should_carry_consumer_data()
        {
            GivenConsumer(7, (e, _) =>
            {
                e.ConsumerData[7] = "fingerprint";
                return e;
            });

            Subject.Read(new List<LocalWorkEvidence> { _file }, EvidencePurpose.NewDownload).Single().ConsumerData.Should().Contain(7, "fingerprint");
        }

        [Test]
        public void should_record_override_only_for_values_the_consumer_changed()
        {
            _file.Number = "5";
            GivenConsumer(1, (e, _) =>
            {
                e.Volume = 12;
                e.Number = "5";
                return e;
            });

            Subject.Read(new List<LocalWorkEvidence> { _file }, EvidencePurpose.NewDownload).Single().Overrides.Should().Be(EvidenceOverrides.Volume);
        }

        [Test]
        public void should_record_no_override_when_consumer_returns_values_unchanged()
        {
            GivenConsumer(1, (e, _) =>
            {
                e.Links.Clear();
                return e;
            });

            Subject.Read(new List<LocalWorkEvidence> { _file }, EvidencePurpose.NewDownload).Single().Overrides.Should().Be(EvidenceOverrides.None);
        }

        [Test]
        public void should_collect_overrides_of_all_consumers()
        {
            GivenConsumer(1, (e, _) =>
            {
                e.Volume = 12;
                return e;
            });
            GivenConsumer(2, (e, _) =>
            {
                e.Number = "7";
                return e;
            });

            Subject.Read(new List<LocalWorkEvidence> { _file }, EvidencePurpose.NewDownload).Single().Overrides.Should().Be(EvidenceOverrides.Volume | EvidenceOverrides.Number);
        }

        [Test]
        public void should_keep_parsed_file_info_when_consumer_changes_it_and_throws()
        {
            _file.FileInfo = Parser.Parser.ParsePath(_file.Path);
            GivenConsumer(1, (e, _) =>
            {
                e.FileInfo.VolumeNumbers = [12];
                throw new InvalidOperationException("lookup failed");
            });

            Subject.Read(new List<LocalWorkEvidence> { _file }, EvidencePurpose.NewDownload);

            _file.FileInfo.VolumeNumbers.Should().Equal(3);
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_let_parsed_file_info_follow_consumer_override()
        {
            _file.FileInfo = Parser.Parser.ParsePath(_file.Path);
            GivenConsumer(1, Volume12WithOtherLink);

            Subject.Read(new List<LocalWorkEvidence> { _file }, EvidencePurpose.NewDownload).Single().FileInfo.VolumeNumbers.Should().Equal(12);
            _file.FileInfo.VolumeNumbers.Should().Equal(3);
        }

        [Test]
        public void should_keep_override_when_later_consumer_returns_fresh_evidence()
        {
            GivenConsumer(1, (e, _) =>
            {
                e.Number = "7";
                return e;
            });
            GivenConsumer(2, (e, _) => new LocalWorkEvidence { Path = e.Path, Volume = e.Volume, Number = e.Number, SeriesTitle = "Series Title" });

            Subject.Read(new List<LocalWorkEvidence> { _file }, EvidencePurpose.NewDownload).Single().Overrides.Should().Be(EvidenceOverrides.Number);
        }

        [Test]
        public void should_give_unparsed_file_the_numbers_of_consumer()
        {
            GivenConsumer(1, (e, _) =>
            {
                e.Number = "1";
                return e;
            });

            var result = Subject.Read(new List<LocalWorkEvidence> { _file }, EvidencePurpose.NewDownload).Single();

            result.FileInfo.ChapterNumbers.Should().Equal(1m);
            result.FileInfo.SeriesTitle.Should().BeNull();
        }
    }
}
