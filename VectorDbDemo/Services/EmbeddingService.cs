using Pgvector;
using System.Text.Json.Serialization;

namespace VectorDbDemo.Services
{
    public class EmbeddingService(HttpClient http, IConfiguration config) : IEmbeddingService
    {
        public async Task<float[]> GetEmbeddingAsync(string text, CancellationToken ct = default)
        {
            var model = config["Embedding:Model"] ?? "nomic-embed-text";

            var requestBody = new OllamaEmbeddingRequest(text, model, true);

            var response = await http.PostAsJsonAsync("api/embeddings/generate", requestBody, ct);
            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync<OllamaEmbeddingResponse>(cancellationToken: ct)
                         ?? throw new InvalidOperationException("Empty response from Ollama.");

            return result.Embedding;
        }

        // DTOs
        private sealed record OllamaEmbeddingRequest(
            [property: JsonPropertyName("text")] string Prompt,
            [property: JsonPropertyName("model")] string Model,
            [property: JsonPropertyName("normalize")] bool normalize = true);

        private sealed record OllamaEmbeddingResponse(
               [property: JsonPropertyName("embedding")] float[] Embedding,
               [property: JsonPropertyName("model")] string Model,
               [property: JsonPropertyName("dimensions")] int Dimensions,
               [property: JsonPropertyName("processingTimeMs")] long ProcessingTimeMs);
    }
}
