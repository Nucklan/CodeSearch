using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using CodeSearch.Models;
using Microsoft.EntityFrameworkCore;
using Pgvector;
using Pgvector.EntityFrameworkCore;

namespace CodeSearch.Services
{
    public class SearchService : ISearchService
    {
        private readonly AppDbContext _dbContext;
        private readonly IOllamaService _ollamaService;

        public SearchService(AppDbContext dbContext, IOllamaService ollamaService)
        {
            _dbContext = dbContext;
            _ollamaService = ollamaService;
        }

        public async Task<List<SearchResult>> SearchAsync(string queryText)
        {
            if (string.IsNullOrWhiteSpace(queryText))
            {
                return new List<SearchResult>();
            }

            var trimmedQuery = queryText.Trim().ToLowerInvariant();

            // 1. Check PostgreSQL query cache
            var cached = await _dbContext.SearchCaches
                .FirstOrDefaultAsync(c => c.QueryKey == trimmedQuery);

            if (cached != null)
            {
                try
                {
                    var results = JsonSerializer.Deserialize<List<SearchResult>>(
                        cached.CachedResultsJson.RootElement.GetRawText());
                    if (results != null)
                    {
                        return results;
                    }
                }
                catch (Exception ex)
                {
                    // If parsing fails, fall back to DB query
                    Console.WriteLine($"Failed to parse cache for '{queryText}': {ex.Message}");
                }
            }

            // 2. Cache miss -> Retrieve embedding from Ollama
            float[] embedding;
            try
            {
                embedding = await _ollamaService.GetEmbeddingAsync(queryText);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ollama embedding call failed: {ex.Message}");
                // Fallback: If Ollama fails, we can perform a basic textual query on title using ILike
                return await TextSearchFallbackAsync(queryText);
            }

            var queryVector = new Vector(embedding);

            // 3. Query PostgreSQL using pgvector Cosine Distance
            // Cosine Similarity = 1 - CosineDistance
            var dbResults = await _dbContext.Posts
                .Select(p => new
                {
                    Post = p,
                    Distance = p.TitleEmbedding!.CosineDistance(queryVector)
                })
                .Select(p => new SearchResult
                {
                    Id = p.Post.Id,
                    Title = p.Post.Title,
                    SourceUrl = p.Post.SourceUrl,
                    Metadata = p.Post.Metadata,
                    Relevance = (1.0 - (double)p.Distance) * 100.0
                })
                .Where(r => r.Relevance > 60.0) // Threshold of 60% relevance
                .OrderByDescending(r => r.Relevance)
                .Take(10)
                .ToListAsync();

            // 4. Save results to Cache
            try
            {
                var jsonString = JsonSerializer.Serialize(dbResults);
                var jsonDoc = JsonDocument.Parse(jsonString);

                var newCache = new SearchCache
                {
                    QueryKey = trimmedQuery,
                    CachedResultsJson = jsonDoc,
                    CreatedAt = DateTime.UtcNow
                };

                // Remove existing cache entry if present
                if (cached != null)
                {
                    _dbContext.SearchCaches.Remove(cached);
                }
                
                await _dbContext.SearchCaches.AddAsync(newCache);
                await _dbContext.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to write cache entry for '{queryText}': {ex.Message}");
            }

            return dbResults;
        }

        public async Task SeedDatabaseAsync()
        {
            // Apply EF Core migrations/ensure database setup
            await _dbContext.Database.EnsureCreatedAsync();

            if (await _dbContext.Posts.AnyAsync())
            {
                Console.WriteLine("Database already contains data. Skipping seeding.");
                return;
            }

            // Locate the stackoverflow-data.json file
            string jsonPath = FindDatasetPath();
            if (string.IsNullOrEmpty(jsonPath) || !File.Exists(jsonPath))
            {
                Console.WriteLine("Dataset stackoverflow-data.json not found. Skipping seeding.");
                return;
            }

            string jsonContent = await File.ReadAllTextAsync(jsonPath);
            var seedData = JsonSerializer.Deserialize<List<SeedPost>>(jsonContent);

            if (seedData == null)
            {
                Console.WriteLine("No seeding data found in JSON.");
                return;
            }

            Console.WriteLine($"Starting database seeding of {seedData.Count} items...");

            foreach (var item in seedData)
            {
                try
                {
                    Console.WriteLine($"Generating embedding for: '{item.Title}'");
                    var embedding = await _ollamaService.GetEmbeddingAsync(item.Title);

                    var post = new Post
                    {
                        Title = item.Title,
                        SourceUrl = item.SourceUrl,
                        Metadata = JsonDocument.Parse(JsonSerializer.Serialize(item.Metadata)),
                        TitleEmbedding = new Vector(embedding)
                    };

                    await _dbContext.Posts.AddAsync(post);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error seeding item '{item.Title}': {ex.Message}");
                }
            }

            await _dbContext.SaveChangesAsync();
            Console.WriteLine("Database seeding completed successfully.");
        }

        private async Task<List<SearchResult>> TextSearchFallbackAsync(string queryText)
        {
            // Basic text similarity fallback using ILike if vector service is offline
            var posts = await _dbContext.Posts
                .Where(p => EF.Functions.ILike(p.Title, $"%{queryText}%"))
                .Take(10)
                .ToListAsync();

            return posts.Select(p => new SearchResult
            {
                Id = p.Id,
                Title = p.Title,
                SourceUrl = p.SourceUrl,
                Metadata = p.Metadata,
                Relevance = 80.0 // Default static relevance for basic text matches
            }).ToList();
        }

        private string FindDatasetPath()
        {
            var pathsToTry = new[]
            {
                "/workspaces/CodeSearch/stackoverflow-data.json",
                Path.Combine(AppContext.BaseDirectory, "stackoverflow-data.json"),
                Path.Combine(Directory.GetCurrentDirectory(), "stackoverflow-data.json"),
                "stackoverflow-data.json"
            };

            foreach (var path in pathsToTry)
            {
                if (File.Exists(path))
                {
                    return path;
                }
            }

            return string.Empty;
        }

        private class SeedPost
        {
            public string Title { get; set; } = string.Empty;
            public string? SourceUrl { get; set; }
            public object? Metadata { get; set; }
        }
    }
}
