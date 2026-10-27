namespace Ocularr.Api.V1.SourceCredits
{
    public class SourceCreditResource
    {
        public required string Code { get; set; }
        public required string Title { get; set; }
        public string? Text { get; set; }
        public string? IconUrl { get; set; }
    }
}
