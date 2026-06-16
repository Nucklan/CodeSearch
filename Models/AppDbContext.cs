using Microsoft.EntityFrameworkCore;
using Pgvector.EntityFrameworkCore;

namespace CodeSearch.Models
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Post> Posts { get; set; } = null!;
        public DbSet<SearchCache> SearchCaches { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Enable extensions
            modelBuilder.HasPostgresExtension("vector");
            modelBuilder.HasPostgresExtension("pg_trgm");
            modelBuilder.HasPostgresExtension("hstore");

            modelBuilder.Entity<Post>(entity =>
            {
                entity.ToTable("dev_posts");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).HasColumnName("id");
                entity.Property(e => e.Title).HasColumnName("title").IsRequired();
                entity.Property(e => e.SourceUrl).HasColumnName("source_url");
                entity.Property(e => e.Metadata).HasColumnName("metadata").HasColumnType("jsonb");
                entity.Property(e => e.TitleEmbedding).HasColumnName("title_embedding").HasColumnType("vector(384)");
            });

            modelBuilder.Entity<SearchCache>(entity =>
            {
                entity.ToTable("search_cache");
                entity.HasKey(e => e.QueryKey);
                entity.Property(e => e.QueryKey).HasColumnName("query_key");
                entity.Property(e => e.CachedResultsJson).HasColumnName("cached_results_json").HasColumnType("jsonb");
                entity.Property(e => e.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("CURRENT_TIMESTAMP");
            });
        }
    }
}
