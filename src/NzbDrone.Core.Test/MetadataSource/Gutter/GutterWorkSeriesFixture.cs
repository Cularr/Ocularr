using System;
using System.Net;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Languages;

namespace NzbDrone.Core.Test.MetadataSource.Gutter
{
    [TestFixture]
    public class GutterWorkSeriesFixture : GutterSeriesInfoTestBase
    {
        [Test]
        public void should_keep_series_of_referenced_work()
        {
            GivenResponse(HttpStatusCode.OK, @"{ ""seriesId"": ""00000000-0000-0000-0000-000000000001"", ""titles"": [ { ""title"": ""Series Title Magazine"", ""language"": ""en"", ""kind"": 0, ""primary"": true } ], ""works"": [ { ""id"": ""00000000-0000-0000-0000-000000000002"", ""kind"": 4, ""extra"": false, ""seriesId"": ""00000000-0000-0000-0000-000000000003"" } ] }");

            var work = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000000001"), Language.English).Works[0];

            work.ForeignSeriesId.Should().Be(new Guid("00000000-0000-0000-0000-000000000003"));
        }

        [Test]
        public void should_give_own_work_the_series_id()
        {
            GivenResponse(HttpStatusCode.OK, @"{ ""seriesId"": ""00000000-0000-0000-0000-000000000001"", ""titles"": [ { ""title"": ""Series Title"", ""language"": ""en"", ""kind"": 0, ""primary"": true } ], ""works"": [ { ""id"": ""00000000-0000-0000-0000-000000000002"", ""kind"": 4, ""extra"": false } ] }");

            var work = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000000001"), Language.English).Works[0];

            work.ForeignSeriesId.Should().Be(new Guid("00000000-0000-0000-0000-000000000001"));
        }
    }
}
