namespace MatchingService.Api.Services
{
    public class EmbeddingServiceOptions
    {
        public string BaseUrl { get; set; } = "http://localhost:8000";
        public string SimilarityPath { get; set; } = "/similarity";
        public int TimeoutSeconds { get; set; } = 120;
    }
}
