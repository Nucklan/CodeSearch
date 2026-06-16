using System.Text.Json;

namespace CodeSearch.Models
{
    public class SearchResult
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? SourceUrl { get; set; }
        public JsonDocument? Metadata { get; set; }
        public double Relevance { get; set; }
    }
}
