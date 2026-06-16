using System;
using System.Text.Json;

namespace CodeSearch.Models
{
    public class SearchCache
    {
        public string QueryKey { get; set; } = string.Empty;
        public JsonDocument CachedResultsJson { get; set; } = null!;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
