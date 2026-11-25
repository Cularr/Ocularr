using System;
using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ComicTests
{
    [TestFixture]
    public class SeriesLocalizationFixture : CoreTest
    {
        private Series _series;
        private List<SeriesTranslation> _translations;

        [SetUp]
        public void Setup()
        {
            _series = new Series
            {
                ForeignSeriesId = Guid.NewGuid(),
                MainTitle = "The Promised Neverland",
                MainOverview = "Main overview",
                Language = Language.German
            };

            _translations = new List<SeriesTranslation>
            {
                new() { Language = Language.German, Title = "Die Neverland", Overview = "Deutsch" },
                new() { Language = Language.French, Title = "Le Neverland", Overview = "" }
            };
        }

        [Test]
        public void should_use_translation_in_series_language()
        {
            _series.Localize(_translations);

            _series.Title.Should().Be("Die Neverland");
            _series.CleanTitle.Should().Be("dieneverland");
            _series.SortTitle.Should().Be("die neverland");
            _series.Overview.Should().Be("Deutsch");
        }

        [Test]
        public void should_fall_back_to_main_title_and_overview()
        {
            _series.Language = Language.Italian;

            _series.Localize(_translations);

            _series.Title.Should().Be("The Promised Neverland");
            _series.SortTitle.Should().Be("promised neverland");
            _series.Overview.Should().Be("Main overview");
        }

        [Test]
        public void should_keep_main_overview_when_translation_has_none()
        {
            _series.Language = Language.French;

            _series.Localize(_translations);

            _series.Title.Should().Be("Le Neverland");
            _series.Overview.Should().Be("Main overview");
        }
    }
}
