using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using Ocularr.Api.V1.CustomFormats;
using Ocularr.Api.V1.Series;
using Ocularr.Api.V1.Works;
using Ocularr.Http.REST;

namespace Ocularr.Api.V1.Parse;

public class ParseResource : RestResource
{
    public string? Title { get; set; }
    public ParsedWorkInfo? ParsedWorkInfo { get; set; }
    public SeriesResource? Series { get; set; }
    public List<WorkResource>? Works { get; set; }
    public List<Language>? Languages { get; set; }
    public List<CustomFormatResource>? CustomFormats { get; set; }
    public int CustomFormatScore { get; set; }
}
