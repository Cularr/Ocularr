using System;
using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.CustomFormats;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class CustomFormatAllowedByProfileSpecificationFixture : CoreTest<CustomFormatAllowedbyProfileSpecification>
    {
        private RemoteChapter _remoteChapter;

        private CustomFormat _format1;
        private CustomFormat _format2;

        [SetUp]
        public void Setup()
        {
            _format1 = new CustomFormat("Awesome Format");
            _format1.Id = 1;

            _format2 = new CustomFormat("Cool Format");
            _format2.Id = 2;

            var fakeSeries = Builder<Series>.CreateNew()
                .With(c => c.QualityProfile = new QualityProfile
                {
                    Cutoff = Quality.HybridFHD.Id,
                    MinFormatScore = 1
                })
                .Build();

            _remoteChapter = new RemoteChapter
            {
                Series = fakeSeries,
                ParsedChapterInfo = new ParsedChapterInfo { Quality = new QualityModel(Quality.RetailSD, new Revision(version: 2)) },
            };

            CustomFormatsTestHelpers.GivenCustomFormats(_format1, _format2);
        }

        [Test]
        public void should_allow_if_format_score_greater_than_min()
        {
            _remoteChapter.CustomFormats = new List<CustomFormat> { _format1 };
            _remoteChapter.Series.QualityProfile.Value.FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems(_format1.Name);
            _remoteChapter.CustomFormatScore = _remoteChapter.Series.QualityProfile.Value.CalculateCustomFormatScore(_remoteChapter.CustomFormats);

            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_deny_if_format_score_not_greater_than_min()
        {
            _remoteChapter.CustomFormats = new List<CustomFormat> { _format2 };
            _remoteChapter.Series.QualityProfile.Value.FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems(_format1.Name);
            _remoteChapter.CustomFormatScore = _remoteChapter.Series.QualityProfile.Value.CalculateCustomFormatScore(_remoteChapter.CustomFormats);

            Console.WriteLine(_remoteChapter.CustomFormatScore);
            Console.WriteLine(_remoteChapter.Series.QualityProfile.Value.MinFormatScore);

            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_deny_if_format_score_not_greater_than_min_2()
        {
            _remoteChapter.CustomFormats = new List<CustomFormat> { _format2, _format1 };
            _remoteChapter.Series.QualityProfile.Value.FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems(_format1.Name);
            _remoteChapter.CustomFormatScore = _remoteChapter.Series.QualityProfile.Value.CalculateCustomFormatScore(_remoteChapter.CustomFormats);

            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_allow_if_all_format_is_defined_in_profile()
        {
            _remoteChapter.CustomFormats = new List<CustomFormat> { _format2, _format1 };
            _remoteChapter.Series.QualityProfile.Value.FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems(_format1.Name, _format2.Name);
            _remoteChapter.CustomFormatScore = _remoteChapter.Series.QualityProfile.Value.CalculateCustomFormatScore(_remoteChapter.CustomFormats);

            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_deny_if_no_format_was_parsed_and_min_score_positive()
        {
            _remoteChapter.CustomFormats = new List<CustomFormat> { };
            _remoteChapter.Series.QualityProfile.Value.FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems(_format1.Name, _format2.Name);
            _remoteChapter.CustomFormatScore = _remoteChapter.Series.QualityProfile.Value.CalculateCustomFormatScore(_remoteChapter.CustomFormats);

            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_allow_if_no_format_was_parsed_min_score_is_zero()
        {
            _remoteChapter.CustomFormats = new List<CustomFormat> { };
            _remoteChapter.Series.QualityProfile.Value.FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems(_format1.Name, _format2.Name);
            _remoteChapter.Series.QualityProfile.Value.MinFormatScore = 0;
            _remoteChapter.CustomFormatScore = _remoteChapter.Series.QualityProfile.Value.CalculateCustomFormatScore(_remoteChapter.CustomFormats);

            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeTrue();
        }
    }
}
