namespace MatchingService.Api.Models
{
    public class SimilarityResponse
    {
        public string Sentence { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public int EmbeddingDimension { get; set; }
        public SimilarityResult? BestMatch { get; set; }
        public ICollection<SimilarityResult> Results { get; set; } = [];
    }

    public class SimilarityResult
    {
        public string Sentence { get; set; } = string.Empty;
        public double CosineSimilarity { get; set; }
    }
}
