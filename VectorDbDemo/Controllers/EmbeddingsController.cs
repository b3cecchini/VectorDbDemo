using Microsoft.AspNetCore.Mvc;
using Pgvector;
using VectorDbDemo.Data;
using VectorDbDemo.Models;
using VectorDbDemo.Services;

namespace VectorDbDemo.Controllers
{
    [ApiController]
    [Route("/api/vectorDemo")]
    public class EmbeddingsController(VectorDbContext db, IEmbeddingService embeddingService) : ControllerBase
    {
        /// <summary>
        /// Accepts a multipart/form-data body with a single "text" field.
        /// Fetches an embedding from Ollama, then stores it in Postgres.
        /// </summary>
        [HttpPost]
        [Consumes("multipart/form-data")]
        [ProducesResponseType<EmbeddingResponse>(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Store(
            [FromForm] EmbeddingRequest request,
            CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(request.Text))
                return BadRequest("'text' field must not be empty.");

            var floats = await embeddingService.GetEmbeddingAsync(request.Text, ct);

            var entry = new EmbeddingEntry
            {
                SourceText = request.Text,
                Embedding = floats
            };

            db.EmbeddingEntries.Add(entry);
            await db.SaveChangesAsync(ct);

            // 3. Return the saved record
            var response = new EmbeddingResponse(entry.Id, entry.SourceText, entry.Embedding, entry.CreatedAt);
            return CreatedAtAction(nameof(Store), new { id = entry.Id }, response);
        }
    }

    public class EmbeddingRequest
    {
        [FromForm]
        public string Text { get; set; } = string.Empty;
    }

    public sealed record EmbeddingResponse(
        int Id,
        string SourceText,
        float[] Embedding,
        DateTime CreatedAt);

    public sealed record SimilarityResult(
        int Id,
        string SourceText,
        double Distance,
        DateTime CreatedAt);
}
