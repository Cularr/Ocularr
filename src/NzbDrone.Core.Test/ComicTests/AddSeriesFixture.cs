using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using FizzWare.NBuilder;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.TvTests
{
    [TestFixture]
    public class AddSeriesFixture : CoreTest<AddSeriesService>
    {
        private Series _fakeSeries;

        [SetUp]
        public void Setup()
        {
            _fakeSeries = Builder<Series>
                .CreateNew()
                .With(s => s.Path = null)
                .Build();
        }

        private void GivenValidSeries(Guid foreignSeriesId)
        {
            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(foreignSeriesId, Language.English))
                  .Returns(new SeriesInfo { Series = _fakeSeries });
        }

        private void GivenValidPath()
        {
            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.GetSeriesFolder(It.IsAny<Series>(), null))
                  .Returns<Series, NamingConfig>((c, n) => c.Title);

            Mocker.GetMock<IAddSeriesValidator>()
                  .Setup(s => s.Validate(It.IsAny<Series>()))
                  .Returns(new ValidationResult());
        }

        [Test]
        public void should_keep_requested_ordering_over_metadata_default()
        {
            _fakeSeries.Ordering = Order.Sequential;

            var newSeries = new Series
            {
                ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000001"),
                RootFolderPath = @"C:\Test\Series",
                Language = Language.English,
                Ordering = Order.Hierarchical
            };

            GivenValidSeries(newSeries.ForeignSeriesId);
            GivenValidPath();

            Subject.AddSeries(newSeries).Ordering.Should().Be(Order.Hierarchical);
        }

        [Test]
        public void should_be_able_to_add_a_series_without_passing_in_title()
        {
            var newSeries = new Series
            {
                ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000001"),
                RootFolderPath = @"C:\Test\Series",
                Language = Language.English
            };

            GivenValidSeries(newSeries.ForeignSeriesId);
            GivenValidPath();

            var series = Subject.AddSeries(newSeries);

            series.Title.Should().Be(_fakeSeries.Title);
        }

        [Test]
        public void should_have_proper_path()
        {
            var newSeries = new Series
            {
                ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000001"),
                RootFolderPath = @"C:\Test\Series",
                Language = Language.English
            };

            GivenValidSeries(newSeries.ForeignSeriesId);
            GivenValidPath();

            var series = Subject.AddSeries(newSeries);

            series.Path.Should().Be(Path.Combine(newSeries.RootFolderPath, _fakeSeries.Title));
        }

        [Test]
        public void should_throw_if_series_validation_fails()
        {
            var newSeries = new Series
            {
                ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000001"),
                Path = @"C:\Test\Series\Title1",
                Language = Language.English
            };

            GivenValidSeries(newSeries.ForeignSeriesId);

            Mocker.GetMock<IAddSeriesValidator>()
                  .Setup(s => s.Validate(It.IsAny<Series>()))
                  .Returns(new ValidationResult(new List<ValidationFailure>
                                                {
                                                    new ValidationFailure("Path", "Test validation failure")
                                                }));

            Assert.Throws<ValidationException>(() => Subject.AddSeries(newSeries));
        }

        [Test]
        public void should_keep_canonical_baka_id_of_merged_series()
        {
            var newSeries = new Series
            {
                ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000001"),
                RootFolderPath = @"C:\Test\Series",
                Language = Language.English
            };

            _fakeSeries.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000002");
            GivenValidSeries(newSeries.ForeignSeriesId);
            GivenValidPath();

            Subject.AddSeries(newSeries).ForeignSeriesId.Should().Be(new Guid("00000000-0000-0000-0000-000000000002"));
        }

        [Test]
        public void should_not_add_merged_series_that_already_exists()
        {
            var newSeries = new Series
            {
                ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000001"),
                RootFolderPath = @"C:\Test\Series",
                Language = Language.English
            };

            _fakeSeries.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000002");
            GivenValidSeries(newSeries.ForeignSeriesId);
            GivenValidPath();

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.AllSeriesForeignSeriesIds())
                  .Returns(new Dictionary<int, Guid> { { 10, new Guid("00000000-0000-0000-0000-000000000002") } });

            Subject.AddSeries(new List<Series> { newSeries });

            Mocker.GetMock<ISeriesService>()
                  .Verify(s => s.AddSeries(It.Is<List<Series>>(l => l.Count == 0)), Times.Once());
        }

        [Test]
        public void should_not_add_single_merged_series_that_already_exists()
        {
            var newSeries = new Series
            {
                ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000001"),
                RootFolderPath = @"C:\Test\Series",
                Language = Language.English
            };

            _fakeSeries.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000002");
            GivenValidSeries(newSeries.ForeignSeriesId);
            GivenValidPath();

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.FindByForeignSeriesId(new Guid("00000000-0000-0000-0000-000000000002")))
                  .Returns(new Series { Id = 10, ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000002") });

            Assert.Throws<ValidationException>(() => Subject.AddSeries(newSeries));
        }

        [Test]
        public void should_throw_validation_error_if_gutter_is_unavailable()
        {
            var newSeries = new Series
            {
                ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000001"),
                Path = @"C:\Test\Series\Title1",
                Language = Language.English
            };

            var request = new HttpRequest("http://gutter.test/v1/series/00000000-0000-0000-0000-000000000001");

            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(newSeries.ForeignSeriesId, Language.English))
                  .Throws(new HttpException(request, new HttpResponse(request, new HttpHeader(), string.Empty, HttpStatusCode.ServiceUnavailable)));

            Assert.Throws<ValidationException>(() => Subject.AddSeries(newSeries))
                  .Errors.Should().Contain(e => e.ErrorMessage.Contains("try again"));

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_throw_if_series_cannot_be_found()
        {
            var newSeries = new Series
            {
                ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000001"),
                Path = @"C:\Test\Series\Title1",
                Language = Language.English
            };

            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(newSeries.ForeignSeriesId, Language.English))
                  .Throws(new SeriesNotFoundException(newSeries.ForeignSeriesId));

            Mocker.GetMock<IAddSeriesValidator>()
                  .Setup(s => s.Validate(It.IsAny<Series>()))
                  .Returns(new ValidationResult(new List<ValidationFailure>
                                                {
                                                    new ValidationFailure("Path", "Test validation failure")
                                                }));

            Assert.Throws<ValidationException>(() => Subject.AddSeries(newSeries));

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_default_missing_language_to_english()
        {
            var newSeries = new Series
            {
                ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000001"),
                RootFolderPath = @"C:\Test\Series"
            };

            GivenValidSeries(newSeries.ForeignSeriesId);
            GivenValidPath();

            var series = Subject.AddSeries(newSeries);

            series.Language.Should().Be(Language.English);
        }

        [Test]
        public void should_fetch_series_info_using_the_language_on_the_series()
        {
            var newSeries = new Series
            {
                ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000001"),
                RootFolderPath = @"C:\Test\Series",
                Language = Language.Spanish
            };

            Mocker.GetMock<IProvideSeriesInfo>()
                  .Setup(s => s.GetSeriesInfo(newSeries.ForeignSeriesId, Language.Spanish))
                  .Returns(new SeriesInfo { Series = _fakeSeries });

            GivenValidPath();

            var series = Subject.AddSeries(newSeries);

            series.Language.Should().Be(Language.Spanish);

            Mocker.GetMock<IProvideSeriesInfo>()
                  .Verify(s => s.GetSeriesInfo(newSeries.ForeignSeriesId, Language.Spanish), Times.Once());
        }

        [Test]
        public void should_validate_series_type_from_gutter_instead_of_submitted_type()
        {
            _fakeSeries.SeriesType = SeriesType.Novel;

            var newSeries = new Series
            {
                ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000001"),
                RootFolderPath = @"C:\Test\Series",
                Language = Language.English,
                SeriesType = SeriesType.Manga
            };

            GivenValidSeries(newSeries.ForeignSeriesId);

            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.GetSeriesFolder(It.IsAny<Series>(), null))
                  .Returns<Series, NamingConfig>((c, n) => c.Title);

            Mocker.GetMock<IAddSeriesValidator>()
                  .Setup(s => s.Validate(It.Is<Series>(v => v.SeriesType == SeriesType.Novel)))
                  .Returns(new ValidationResult(new List<ValidationFailure> { new ValidationFailure("SeriesType", "Novels are not supported") }));

            Assert.Throws<ValidationException>(() => Subject.AddSeries(newSeries));

            Mocker.GetMock<ISeriesService>()
                  .Verify(v => v.AddSeries(It.IsAny<Series>()), Times.Never());
        }
    }
}
