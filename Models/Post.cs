using System.Text.Json;
using Pgvector;

namespace CodeSearch.Models
{
    public class Post
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? SourceUrl { get; set; }
        public JsonDocument? Metadata { get; set; }
        public Vector? TitleEmbedding { get; set; }
    }
}
