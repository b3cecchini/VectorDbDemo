using Microsoft.EntityFrameworkCore;
using Pgvector;
using VectorDbDemo.Models;
using Microsoft.EntityFrameworkCore.Storage.Value­Conversion;

namespace VectorDbDemo.Data
{
    public class VectorDbContext(DbContextOptions<VectorDbContext> options) : DbContext(options)
    {
        public DbSet<EmbeddingEntry> EmbeddingEntries => Set<EmbeddingEntry>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasPostgresExtension("vector");

            modelBuilder.Entity<EmbeddingEntry>(entity =>
            {

                entity.Property(e => e.Embedding)
                      .HasConversion(
                          v => new Vector(v),
                          v => v.ToArray()
                      )
                      .HasColumnType("vector(768)")
                      .Metadata.SetValueConverter(
                          new ValueConverter<float[], Vector>(
                              v => new Vector(v),
                              v => v.ToArray()
                          )
                );

                // Let Postgres set the default rather than the application
                entity.Property(e => e.CreatedAt)
                      .HasDefaultValueSql("now()");
            });
        }
    }
}
