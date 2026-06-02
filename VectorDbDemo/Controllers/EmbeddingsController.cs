using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pgvector;
using Pgvector.EntityFrameworkCore;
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

        /// <summary>
        /// Endpoint to find similar vectors against a search query
        /// </summary>
        /// <param name="query"> Text Query (will become an embedding but not stored in the db)</param>
        /// <param name="ct"> Canellation Token</param>
        /// <returns></returns>
        [HttpGet("search")]
        [ProducesResponseType<List<SimilarityResult>>(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Search([FromQuery] string query, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(query))
                return BadRequest("'query' parameter must not be empty.");

            // 1. Embed the search query using the same model as stored embeddings
            var floats = await embeddingService.GetEmbeddingAsync(query, ct);
            var queryVector = new Vector(floats);

            // 2. Order by cosine distance (smallest = most similar) and take top 5.
            //    CosineDistance is translated by Pgvector.EntityFrameworkCore into
            //    the <=> operator in Postgres, so this runs entirely in the database.
            var results = await db.EmbeddingEntries
                .OrderBy(e => e.Embedding.CosineDistance(queryVector))
                .Take(5)
                .Select(e => new SimilarityResult(
                    e.Id,
                    e.SourceText,
                    e.Embedding.CosineDistance(queryVector),
                    e.CreatedAt))
                .ToListAsync(ct);

            return Ok(results);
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
