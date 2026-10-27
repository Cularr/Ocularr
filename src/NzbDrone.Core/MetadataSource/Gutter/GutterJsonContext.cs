using System.Collections.Generic;
using System.Text.Json.Serialization;
using NzbDrone.Core.MetadataSource.Gutter.Resource;

namespace NzbDrone.Core.MetadataSource.Gutter
{
    [JsonSerializable(typeof(SeriesResource))]
    [JsonSerializable(typeof(SearchResults))]
    [JsonSerializable(typeof(SearchResponse))]
    [JsonSerializable(typeof(AlternativeTitleResource))]
    [JsonSerializable(typeof(CreatorResource))]
    [JsonSerializable(typeof(PublisherResource))]
    [JsonSerializable(typeof(ExternalLinkResource))]
    [JsonSerializable(typeof(RatingResource))]
    [JsonSerializable(typeof(ImageResource))]
    [JsonSerializable(typeof(WorkResource))]
    [JsonSerializable(typeof(WorkBindingResource))]
    [JsonSerializable(typeof(WorkCollectionResource))]
    [JsonSerializable(typeof(WorkReplacementResource))]
    [JsonSerializable(typeof(List<SourceResource>))]
    [JsonSourceGenerationOptions(
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        GenerationMode = JsonSourceGenerationMode.Default)]
    public partial class GutterJsonContext : JsonSerializerContext
    {
    }
}
