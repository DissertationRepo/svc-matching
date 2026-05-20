using MatchingService.Api.Models;
using MatchingService.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace MatchingService.Api.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class MatchController : ControllerBase
    {
        private readonly IEmbeddingSimilarityClient _embeddingSimilarityClient;
        private readonly ILogger<MatchController> _logger;

        public MatchController(
            IEmbeddingSimilarityClient embeddingSimilarityClient,
            ILogger<MatchController> logger)
        {
            _embeddingSimilarityClient = embeddingSimilarityClient ?? throw new ArgumentNullException(nameof(embeddingSimilarityClient));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        [HttpPost("similarity")]
        [HttpPost("/similarity")]
        public async Task<IActionResult> CalculateSimilarity(
            [FromBody] SimilarityRequest request,
            CancellationToken cancellationToken)
        {
            if (request is null)
            {
                return BadRequest("Request body is required.");
            }

            if (string.IsNullOrWhiteSpace(request.Sentence))
            {
                return BadRequest("Provide a non-empty 'sentence' value.");
            }

            if (request.Sentences is null || request.Sentences.Count == 0)
            {
                return BadRequest("Provide a non-empty 'sentences' array.");
            }

            var invalidIndexes = request.Sentences
                .Select((sentence, index) => new { sentence, index })
                .Where(item => string.IsNullOrWhiteSpace(item.sentence))
                .Select(item => item.index)
                .ToArray();

            if (invalidIndexes.Length > 0)
            {
                return BadRequest(new
                {
                    error = "Every item in 'sentences' must be a non-empty string.",
                    invalidIndexes
                });
            }

            var sourceSentence = request.Sentence.Trim();
            var comparedSentences = request.Sentences
                .Select(sentence => sentence.Trim())
                .ToArray();

            try
            {
                var embeddingResponse = await _embeddingSimilarityClient.CalculateSimilarityAsync(
                    sourceSentence,
                    comparedSentences,
                    cancellationToken);

                var orderedResults = embeddingResponse.Results
                    .Select(result => new SimilarityResult
                    {
                        Sentence = result.Sentence,
                        CosineSimilarity = result.CosineSimilarity
                    })
                    .OrderByDescending(result => result.CosineSimilarity)
                    .ToArray();

                var response = new SimilarityResponse
                {
                    Sentence = embeddingResponse.Sentence,
                    Model = embeddingResponse.Model,
                    EmbeddingDimension = embeddingResponse.EmbeddingDimension,
                    BestMatch = orderedResults.FirstOrDefault(),
                    Results = orderedResults
                };

                return Ok(response);
            }
            catch (EmbeddingServiceException ex)
            {
                _logger.LogError(
                    ex,
                    "Embedding service returned {StatusCode}. Body: {ResponseBody}",
                    ex.StatusCode,
                    ex.ResponseBody);

                return StatusCode(StatusCodes.Status502BadGateway, new
                {
                    error = "Embedding service request failed.",
                    statusCode = (int)ex.StatusCode,
                    responseBody = ex.ResponseBody,
                    forwardedRequestBody = ex.RequestBody
                });
            }
            catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Embedding service request timed out.");
                return StatusCode(StatusCodes.Status504GatewayTimeout, new
                {
                    error = "Embedding service request timed out."
                });
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Could not reach embedding service.");
                return StatusCode(StatusCodes.Status502BadGateway, new
                {
                    error = "Could not reach embedding service."
                });
            }
        }
    }
}
