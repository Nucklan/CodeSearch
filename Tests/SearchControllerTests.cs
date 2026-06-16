using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using CodeSearch.Controller;
using CodeSearch.Models;
using CodeSearch.Services;
using Xunit;

namespace CodeSearch.Tests
{
    public class SearchControllerTests
    {
        [Fact]
        public async Task Search_ShouldReturnBadRequest_WhenQueryIsEmpty()
        {
            // Arrange
            var mockSearchService = new MockSearchService();
            var controller = new SearchController(mockSearchService, Microsoft.Extensions.Logging.Abstractions.NullLogger<SearchController>.Instance);

            // Act
            var result = await controller.Search("");

            // Assert
            Assert.IsType<BadRequestObjectResult>(result.Result);
        }

        [Fact]
        public async Task Search_ShouldReturnOkWithResults_WhenQueryIsValid()
        {
            // Arrange
            var mockSearchService = new MockSearchService();
            var expectedResults = new List<SearchResult>
            {
                new SearchResult { Id = 1, Title = "Test Title", Relevance = 85.5 }
            };
            mockSearchService.RegisterResults("csharp", expectedResults);
            
            var controller = new SearchController(mockSearchService, Microsoft.Extensions.Logging.Abstractions.NullLogger<SearchController>.Instance);

            // Act
            var result = await controller.Search("csharp");

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result.Result);
            var actualResults = Assert.IsType<List<SearchResult>>(okResult.Value);
            Assert.Single(actualResults);
            Assert.Equal("Test Title", actualResults[0].Title);
        }

        private class MockSearchService : ISearchService
        {
            private readonly Dictionary<string, List<SearchResult>> _results = new();

            public void RegisterResults(string query, List<SearchResult> results)
            {
                _results[query] = results;
            }

            public Task<List<SearchResult>> SearchAsync(string queryText)
            {
                if (_results.TryGetValue(queryText, out var list))
                {
                    return Task.FromResult(list);
                }
                return Task.FromResult(new List<SearchResult>());
            }

            public Task SeedDatabaseAsync()
            {
                return Task.CompletedTask;
            }
        }
    }
}
