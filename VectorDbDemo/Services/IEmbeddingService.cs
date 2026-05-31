namespace VectorDbDemo.Services
{
    public interface IEmbeddingService
    {
        /// <summary>
        /// Send <paramref name="text"/> to the embedding service and return the float vector.
        /// </summary>
        Task<float[]> GetEmbeddingAsync(string text, CancellationToken ct = default);
    }
}
