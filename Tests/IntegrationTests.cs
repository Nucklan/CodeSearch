using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using CodeSearch.Models;
using CodeSearch.Services;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using Xunit;

namespace CodeSearch.Tests
{
    public static class TestHelper
    {
        public static bool IsDockerAvailable()
        {
            return File.Exists("/var/run/docker.sock") || 
                   !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DOCKER_HOST"));
        }
    }

    public class IntegrationTests : IClassFixture<DatabaseTestFixture>
    {
        private readonly DatabaseTestFixture _fixture;

        public IntegrationTests(DatabaseTestFixture fixture)
        {
            _fixture = fixture;
        }

        [Fact]
        public async Task Search_ShouldReturnBlazorState_WhenQueryingForWebseiteAktualisiertNicht()
        {
            // Skip test dynamically if Docker is not available
            if (!TestHelper.IsDockerAvailable())
            {
                Console.WriteLine("Skipping integration test: Docker is not available.");
                return;
            }

            // Arrange
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseNpgsql(_fixture.DbContainer.GetConnectionString(), o => o.UseVector())
                .Options;

            using var context = new AppDbContext(options);
            await context.Database.EnsureCreatedAsync();

            // Seed test data with specific 384-dimensional embeddings (using standard pgvector dimensions)
            var vectorEf = CreatePaddedVector(1.0f, 0.0f, 0.0f);
            var vectorDocker = CreatePaddedVector(0.0f, 1.0f, 0.0f);
            var vectorBlazor = CreatePaddedVector(0.0f, 0.0f, 1.0f);

            var postEf = new Post
            {
                Title = "EF Core Error",
                SourceUrl = "https://example.com/ef",
                Metadata = JsonDocument.Parse("{\"tags\": [\"ef\"]}"),
                TitleEmbedding = new Pgvector.Vector(vectorEf)
            };

            var postDocker = new Post
            {
                Title = "Docker Setup",
                SourceUrl = "https://example.com/docker",
                Metadata = JsonDocument.Parse("{\"tags\": [\"docker\"]}"),
                TitleEmbedding = new Pgvector.Vector(vectorDocker)
            };

            var postBlazor = new Post
            {
                Title = "Blazor State",
                SourceUrl = "https://example.com/blazor",
                Metadata = JsonDocument.Parse("{\"tags\": [\"blazor\"]}"),
                TitleEmbedding = new Pgvector.Vector(vectorBlazor)
            };

            await context.Posts.AddRangeAsync(postEf, postDocker, postBlazor);
            await context.SaveChangesAsync();

            // Setup Mock Ollama Service
            var mockOllama = new MockOllamaService();
            mockOllama.RegisterEmbedding("Webseite aktualisiert nicht", vectorBlazor);

            var searchService = new SearchService(context, mockOllama, Microsoft.Extensions.Logging.Abstractions.NullLogger<SearchService>.Instance);

            // Act
            var results = await searchService.SearchAsync("Webseite aktualisiert nicht");

            // Assert
            Assert.NotEmpty(results);
            Assert.Equal("Blazor State", results[0].Title);
            Assert.True(results[0].Relevance > 99.0); // Perfect cosine similarity
        }

        private float[] CreatePaddedVector(float x, float y, float z)
        {
            var vector = new float[384];
            vector[0] = x;
            vector[1] = y;
            vector[2] = z;
            return vector;
        }

        private class MockOllamaService : IOllamaService
        {
            private readonly Dictionary<string, float[]> _embeddings = new();

            public void RegisterEmbedding(string text, float[] vector)
            {
                _embeddings[text] = vector;
            }

            public Task<float[]> GetEmbeddingAsync(string text)
            {
                if (_embeddings.TryGetValue(text, out var vector))
                {
                    return Task.FromResult(vector);
                }
                return Task.FromResult(new float[384]);
            }
        }
    }

    public class DatabaseTestFixture : IAsyncLifetime
    {
        public PostgreSqlContainer DbContainer { get; } = TestHelper.IsDockerAvailable() 
            ? new PostgreSqlBuilder().WithImage("pgvector/pgvector:pg18-bookworm").Build()
            : null!;

        public async Task InitializeAsync()
        {
            if (TestHelper.IsDockerAvailable())
            {
                await DbContainer.StartAsync();
            }
        }

        public async Task DisposeAsync()
        {
            if (TestHelper.IsDockerAvailable() && DbContainer != null)
            {
                await DbContainer.DisposeAsync();
            }
        }
    }
}
