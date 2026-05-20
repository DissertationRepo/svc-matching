namespace MatchingService.Api.Models
{
    public class SimilarityRequest
    {
        public string? Sentence { get; set; }
        public ICollection<string>? Sentences { get; set; }
    }
}
