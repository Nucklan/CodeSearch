using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace CodeSearch.Services
{
    public class OllamaService : IOllamaService
    {
        private readonly HttpClient _httpClient;
        private const string ModelName = "all-minilm";

        public OllamaService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<float[]> GetEmbeddingAsync(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new ArgumentException("Input text cannot be null or empty.", nameof(text));
            }

            var request = new EmbedRequest
            {
                Model = ModelName,
                Input = text
            };

            var response = await _httpClient.PostAsJsonAsync("/api/embed", request);
            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync<EmbedResponse>();
            if (result?.Embeddings == null || result.Embeddings.Length == 0)
            {
                throw new Exception("Failed to retrieve embeddings from Ollama.");
            }

            return result.Embeddings[0];
        }

        private class EmbedRequest
        {
            [JsonPropertyName("model")]
            public string Model { get; set; } = string.Empty;

            [JsonPropertyName("input")]
            public string Input { get; set; } = string.Empty;
        }

        private class EmbedResponse
        {
            [JsonPropertyName("model")]
            public string Model { get; set; } = string.Empty;

            [JsonPropertyName("embeddings")]
            public float[][] Embeddings { get; set; } = null!;
        }
    }
}
