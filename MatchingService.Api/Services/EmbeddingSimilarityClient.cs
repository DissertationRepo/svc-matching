using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace MatchingService.Api.Services
{
    public interface IEmbeddingSimilarityClient
    {
        Task<EmbeddingSimilarityResponse> CalculateSimilarityAsync(
            string sentence,
            IReadOnlyCollection<string> sentences,
            CancellationToken cancellationToken = default);
    }

    public class EmbeddingSimilarityClient : IEmbeddingSimilarityClient
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        private readonly HttpClient _httpClient;
        private readonly EmbeddingServiceOptions _options;

        public EmbeddingSimilarityClient(HttpClient httpClient, IOptions<EmbeddingServiceOptions> options)
        {
            _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
            _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        }

        public async Task<EmbeddingSimilarityResponse> CalculateSimilarityAsync(
            string sentence,
            IReadOnlyCollection<string> sentences,
            CancellationToken cancellationToken = default)
        {
            var requestBody = JsonSerializer.Serialize(
                new
                {
                    sentence,
                    sentences
                },
                JsonOptions);

            using var content = new StringContent(requestBody, Encoding.UTF8, "application/json");
            using var response = await _httpClient.PostAsync(
                _options.SimilarityPath,
                content,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new EmbeddingServiceException(response.StatusCode, errorBody, requestBody);
            }

            var result = await response.Content.ReadFromJsonAsync<EmbeddingSimilarityResponse>(
                JsonOptions,
                cancellationToken: cancellationToken);

            if (result is null)
            {
                throw new EmbeddingServiceException(
                    response.StatusCode,
                    "Embedding service returned an empty response.",
                    requestBody);
            }

            return result;
        }
    }

    public class EmbeddingServiceException : Exception
    {
        public EmbeddingServiceException(
            HttpStatusCode statusCode,
            string responseBody,
            string requestBody)
            : base($"Embedding service request failed with status {(int)statusCode}.")
        {
            StatusCode = statusCode;
            ResponseBody = responseBody;
            RequestBody = requestBody;
        }

        public HttpStatusCode StatusCode { get; }
        public string ResponseBody { get; }
        public string RequestBody { get; }
    }

    public class EmbeddingSimilarityResponse
    {
        [JsonPropertyName("sentence")]
        public string Sentence { get; set; } = string.Empty;

        [JsonPropertyName("embedding_dimension")]
        public int EmbeddingDimension { get; set; }

        [JsonPropertyName("model")]
        public string Model { get; set; } = string.Empty;

        [JsonPropertyName("results")]
        public ICollection<EmbeddingSimilarityResult> Results { get; set; } = [];
    }

    public class EmbeddingSimilarityResult
    {
        [JsonPropertyName("sentence")]
        public string Sentence { get; set; } = string.Empty;

        [JsonPropertyName("cosine_similarity")]
        public double CosineSimilarity { get; set; }
    }
}
