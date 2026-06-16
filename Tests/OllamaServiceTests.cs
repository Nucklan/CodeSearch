using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using CodeSearch.Services;
using Xunit;

namespace CodeSearch.Tests
{
    public class OllamaServiceTests
    {
        [Fact]
        public async Task GetEmbeddingAsync_ShouldReturnEmbedding_WhenOllamaRespondsSuccessfully()
        {
            // Arrange
            var jsonResponse = @"{
                ""model"": ""all-minilm"",
                ""embeddings"": [
                    [0.1, 0.2, 0.3]
                ]
            }";

            var handler = new MockHttpMessageHandler(jsonResponse, HttpStatusCode.OK);
            var httpClient = new HttpClient(handler)
            {
                BaseAddress = new Uri("http://localhost:11434")
            };
            var service = new OllamaService(httpClient);

            // Act
            var result = await service.GetEmbeddingAsync("test");

            // Assert
            Assert.NotNull(result);
            Assert.Equal(3, result.Length);
            Assert.Equal(0.1f, result[0]);
            Assert.Equal(0.2f, result[1]);
            Assert.Equal(0.3f, result[2]);
        }

        [Fact]
        public async Task GetEmbeddingAsync_ShouldThrowException_WhenInputIsEmpty()
        {
            // Arrange
            var httpClient = new HttpClient();
            var service = new OllamaService(httpClient);

            // Act & Assert
            await Assert.ThrowsAsync<ArgumentException>(() => service.GetEmbeddingAsync(""));
        }

        private class MockHttpMessageHandler : HttpMessageHandler
        {
            private readonly string _responseContent;
            private readonly HttpStatusCode _statusCode;

            public MockHttpMessageHandler(string responseContent, HttpStatusCode statusCode)
            {
                _responseContent = responseContent;
                _statusCode = statusCode;
            }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                var response = new HttpResponseMessage(_statusCode)
                {
                    Content = new StringContent(_responseContent, System.Text.Encoding.UTF8, "application/json")
                };
                return Task.FromResult(response);
            }
        }
    }
}
