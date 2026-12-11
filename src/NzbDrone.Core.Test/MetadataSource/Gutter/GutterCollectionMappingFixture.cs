using System;
using System.Linq;
using System.Net;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.MetadataSource.Gutter
{
    [TestFixture]
    public class GutterCollectionMappingFixture : GutterSeriesInfoTestBase
    {
        [TestCase("true", WorkCountType.Extra)]
        [TestCase("false", WorkCountType.Main)]
        public void should_map_extra_of_work(string extra, WorkCountType expected)
        {
            GivenResponse(HttpStatusCode.OK, $@"{{ ""seriesId"": ""00000000-0000-0000-0000-000000000001"", ""titles"": [ {{ ""title"": ""Series"", ""language"": ""en"", ""kind"": 0, ""primary"": true }} ], ""works"": [ {{ ""id"": ""00000000-0000-0000-0000-000000000002"", ""kind"": 4, ""extra"": {extra} }} ] }}");

            var info = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000000001"), Language.English);

            info.Works.Single().CountType.Should().Be(expected);
        }

        [TestCase(0, WorkKind.Unknown)]
        [TestCase(1, WorkKind.Volume)]
        [TestCase(2, WorkKind.Magazine)]
        [TestCase(4, WorkKind.Chapter)]
        public void should_map_kind_of_collection(int kind, WorkKind expected)
        {
            GivenResponse(HttpStatusCode.OK, $@"{{ ""seriesId"": ""00000000-0000-0000-0000-000000000001"", ""titles"": [ {{ ""title"": ""Series"", ""language"": ""en"", ""kind"": 0, ""primary"": true }} ], ""collections"": [ {{ ""collectionId"": ""00000000-0000-0000-0000-000000000003"", ""kind"": {kind}, ""medium"": 0, ""readingDirection"": 0, ""workIds"": [] }} ] }}");

            var info = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000000001"), Language.English);

            info.Collections.Single().Collection.Kind.Should().Be(expected);
        }

        [TestCase(0, WorkCollectionMedium.Unknown)]
        [TestCase(1, WorkCollectionMedium.Paperback)]
        [TestCase(2, WorkCollectionMedium.Hardcover)]
        [TestCase(3, WorkCollectionMedium.Digital)]
        [TestCase(4, WorkCollectionMedium.Print)]
        public void should_map_medium_of_collection(int medium, WorkCollectionMedium expected)
        {
            GivenResponse(HttpStatusCode.OK, $@"{{ ""seriesId"": ""00000000-0000-0000-0000-000000000001"", ""titles"": [ {{ ""title"": ""Series"", ""language"": ""en"", ""kind"": 0, ""primary"": true }} ], ""collections"": [ {{ ""collectionId"": ""00000000-0000-0000-0000-000000000003"", ""kind"": 1, ""language"": ""de"", ""medium"": {medium}, ""readingDirection"": 2, ""editionName"": ""Deluxe Edition"", ""workIds"": [] }} ] }}");

            var collection = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000000001"), Language.English).Collections.Single().Collection;

            collection.Medium.Should().Be(expected);
            collection.Language.Should().Be("de");
            collection.EditionName.Should().Be("Deluxe Edition");
        }

        [TestCase("3", 3)]
        [TestCase("null", null)]
        public void should_map_position_of_binding(string position, int? expected)
        {
            GivenResponse(HttpStatusCode.OK, $@"{{ ""seriesId"": ""00000000-0000-0000-0000-000000000001"", ""titles"": [ {{ ""title"": ""Series"", ""language"": ""en"", ""kind"": 0, ""primary"": true }} ], ""works"": [ {{ ""id"": ""00000000-0000-0000-0000-000000000002"", ""kind"": 1, ""extra"": false }}, {{ ""id"": ""00000000-0000-0000-0000-000000000003"", ""kind"": 4, ""extra"": false }} ], ""bindings"": [ {{ ""parentWorkId"": ""00000000-0000-0000-0000-000000000002"", ""childWorkId"": ""00000000-0000-0000-0000-000000000003"", ""position"": {position} }} ] }}");

            var info = Subject.GetSeriesInfo(new Guid("00000000-0000-0000-0000-000000000001"), Language.English);

            info.Bindings.Single().Position.Should().Be(expected);
        }
    }
}
