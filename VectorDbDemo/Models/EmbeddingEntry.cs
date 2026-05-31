using Pgvector;

namespace VectorDbDemo.Models
{
    public class EmbeddingEntry
    {
        public int Id { get; set; }
        public string SourceText { get; set; } = string.Empty;
        public float[] Embedding { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
    }
}
