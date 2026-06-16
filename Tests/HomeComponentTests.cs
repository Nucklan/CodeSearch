using Bunit;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CodeSearch.Components.Pages;
using CodeSearch.Models;
using CodeSearch.Services;
using Xunit;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;

namespace CodeSearch.Tests
{
    public class HomeComponentTests : TestContext
    {
        public HomeComponentTests()
        {
            // Set up default loose JSInterop calls for localStorage
            JSInterop.Setup<string>("localStorage.getItem", "searchHistory").SetResult(null);
            JSInterop.SetupVoid("localStorage.setItem", _ => true).SetVoidResult();
        }

        [Fact]
        public void HomeComponent_ShouldShowLandingState_OnInitialLoad()
        {
            // Arrange
            var mockSearch = new MockSearchService();
            Services.AddSingleton<ISearchService>(mockSearch);

            // Mock search history in local storage
            JSInterop.Setup<string>("localStorage.getItem", "searchHistory")
                .SetResult("[\"query1\",\"query2\",\"query3\",\"query4\"]");

            // Act
            var cut = RenderComponent<Home>();

            // Assert: Should show landing title "CodeSearch" and search history
            Assert.Contains("CodeSearch", cut.Markup);
            Assert.Contains("Letzte Suchen", cut.Markup);
            
            var buttons = cut.FindAll(".suggestion-btn");
            Assert.Equal(4, buttons.Count);
            Assert.Equal("query1", buttons[0].TextContent);
        }

        [Fact]
        public async Task HomeComponent_ShouldPerformSearch_WhenSuggestionButtonClicked()
        {
            // Arrange
            var mockSearch = new MockSearchService();
            var expectedResults = new List<SearchResult>
            {
                new SearchResult 
                { 
                    Id = 1, 
                    Title = "EF Core Migrations Title", 
                    Relevance = 95.0,
                    Metadata = JsonDocument.Parse("{\"author\":\"test_user\",\"upvotes\":10,\"tags\":[\"ef\"],\"answers\":[\"This is the answer\"],\"code_snippets\":[\"var x = 1;\"]}")
                }
            };
            mockSearch.RegisterResults("EF Core migrations in .NET", expectedResults);
            Services.AddSingleton<ISearchService>(mockSearch);

            // Mock search history to have the button we want to click
            JSInterop.Setup<string>("localStorage.getItem", "searchHistory")
                .SetResult("[\"query1\",\"EF Core migrations in .NET\"]");

            var cut = RenderComponent<Home>();

            // Act: Click on the "EF Core migrations in .NET" suggestion button (index 1)
            var buttons = cut.FindAll(".suggestion-btn");
            var efButton = buttons[1];
            
            await cut.InvokeAsync(() => efButton.Click());

            // Assert: Verify that the result is rendered in the UI
            var card = cut.Find(".result-card");
            Assert.NotNull(card);
            Assert.Contains("EF Core Migrations Title", cut.Markup);
            Assert.Contains("95.0% Relevanz", cut.Markup);

            // The first card should be auto-expanded
            Assert.Contains("test_user", cut.Markup);
            Assert.Contains("This is the answer", cut.Markup);
            Assert.Contains("x = 1;", cut.Markup);
        }

        [Fact]
        public async Task HomeComponent_ShouldPerformSearchWithDebounce_WhenUserTypes()
        {
            // Arrange
            var mockSearch = new MockSearchService();
            var expectedResults = new List<SearchResult>
            {
                new SearchResult 
                { 
                    Id = 1, 
                    Title = "Debounced Result Title", 
                    Relevance = 88.0,
                    Metadata = JsonDocument.Parse("{\"author\":\"debounced_user\",\"upvotes\":10,\"tags\":[\"test\"],\"answers\":[\"Debounced answer\"],\"code_snippets\":[]}")
                }
            };
            mockSearch.RegisterResults("csharp", expectedResults);
            Services.AddSingleton<ISearchService>(mockSearch);

            var cut = RenderComponent<Home>();

            // Act: Type query in the search input
            var input = cut.Find(".search-input");
            input.Input("csharp");

            // Assert: Wait up to 2 seconds for the debounce delay to expire and results to render
            cut.WaitForState(() => cut.FindAll(".result-card").Count > 0, TimeSpan.FromSeconds(2));

            // Verify results are rendered
            Assert.Contains("Debounced Result Title", cut.Markup);
            Assert.Contains("debounced_user", cut.Markup);
        }

        [Fact]
        public async Task HomeComponent_ShouldToggleAccordion_WhenCardHeaderClicked()
        {
            // Arrange
            var mockSearch = new MockSearchService();
            var expectedResults = new List<SearchResult>
            {
                new SearchResult 
                { 
                    Id = 1, 
                    Title = "Title 1", 
                    Relevance = 95.0,
                    Metadata = JsonDocument.Parse("{\"author\":\"author1\",\"upvotes\":5,\"tags\":[\"tag1\"],\"answers\":[\"Answer 1\"],\"code_snippets\":[\"code1\"]}")
                }
            };
            mockSearch.RegisterResults("test query", expectedResults);
            Services.AddSingleton<ISearchService>(mockSearch);

            var cut = RenderComponent<Home>();

            // Act: Trigger search by simulating typing and waiting for debounce
            var input = cut.Find(".search-input");
            input.Input("test query");
            cut.WaitForState(() => cut.FindAll(".result-card").Count > 0, TimeSpan.FromSeconds(2));

            // Assert: First result card is auto-expanded by default (has "expanded" class)
            var card = cut.Find(".result-card");
            Assert.Contains("expanded", card.ClassName);
            Assert.Contains("author1", cut.Markup);

            // Act: Click header to collapse it
            var headerRow = cut.Find(".result-header-row");
            await cut.InvokeAsync(() => headerRow.Click());

            // Assert: Verify that the card is collapsed (no longer has "expanded" class or displays details)
            card = cut.Find(".result-card");
            Assert.DoesNotContain("expanded", card.ClassName);
            Assert.DoesNotContain("author1", cut.Markup);
        }

        [Fact]
        public async Task HomeComponent_ShouldClearSearch_WhenClearButtonClicked()
        {
            // Arrange
            var mockSearch = new MockSearchService();
            var expectedResults = new List<SearchResult>
            {
                new SearchResult 
                { 
                    Id = 1, 
                    Title = "Some Title", 
                    Relevance = 95.0,
                    Metadata = JsonDocument.Parse("{\"author\":\"author1\",\"upvotes\":5,\"tags\":[\"tag1\"],\"answers\":[\"Answer 1\"],\"code_snippets\":[]}")
                }
            };
            mockSearch.RegisterResults("query to clear", expectedResults);
            Services.AddSingleton<ISearchService>(mockSearch);

            // Mock search history to have something so we can verify the history renders after clear
            JSInterop.Setup<string>("localStorage.getItem", "searchHistory")
                .SetResult("[\"query to clear\"]");

            var cut = RenderComponent<Home>();

            // Act: Perform search by simulating user typing
            var input = cut.Find(".search-input");
            input.Input("query to clear");
            cut.WaitForState(() => cut.FindAll(".result-card").Count > 0, TimeSpan.FromSeconds(2));

            // Verify results are rendered and the clear button is shown
            Assert.Contains("Some Title", cut.Markup);
            var clearButton = cut.Find(".clear-search-btn");
            Assert.NotNull(clearButton);

            // Act: Click the clear button
            await cut.InvokeAsync(() => clearButton.Click());

            // Assert: Verify input is empty and results are cleared
            var updatedInput = cut.Find(".search-input");
            Assert.Equal(string.Empty, updatedInput.GetAttribute("value"));
            Assert.Empty(cut.FindAll(".result-card"));
            Assert.Contains("Letzte Suchen", cut.Markup); // Back to landing state showing history
        }

        [Fact]
        public async Task HomeComponent_ShouldPerformSearchForTag_WhenTagBadgeClicked()
        {
            // Arrange
            var mockSearch = new MockSearchService();
            var initialResults = new List<SearchResult>
            {
                new SearchResult 
                { 
                    Id = 1, 
                    Title = "Initial Title", 
                    Relevance = 95.0,
                    Metadata = JsonDocument.Parse("{\"author\":\"author1\",\"upvotes\":5,\"tags\":[\"csharp-tag\"],\"answers\":[\"Answer 1\"],\"code_snippets\":[]}")
                }
            };
            var tagResults = new List<SearchResult>
            {
                new SearchResult 
                { 
                    Id = 2, 
                    Title = "Tag-specific Title", 
                    Relevance = 99.0,
                    Metadata = JsonDocument.Parse("{\"author\":\"author2\",\"upvotes\":10,\"tags\":[\"csharp-tag\"],\"answers\":[\"Answer 2\"],\"code_snippets\":[]}")
                }
            };
            
            mockSearch.RegisterResults("initial search", initialResults);
            mockSearch.RegisterResults("csharp-tag", tagResults);
            Services.AddSingleton<ISearchService>(mockSearch);

            var cut = RenderComponent<Home>();

            // Act: Perform initial search
            var input = cut.Find(".search-input");
            input.Input("initial search");
            cut.WaitForState(() => cut.FindAll(".result-card").Count > 0, TimeSpan.FromSeconds(2));

            // Verify the tag badge is rendered
            var tagButton = cut.Find(".tag-badge");
            Assert.NotNull(tagButton);
            Assert.Equal("#csharp-tag", tagButton.TextContent);

            // Act: Click the tag badge button
            await cut.InvokeAsync(() => tagButton.Click());

            // Assert: Wait for tag search results to load
            cut.WaitForState(() => cut.Markup.Contains("Tag-specific Title"), TimeSpan.FromSeconds(2));
            
            // Verify tag results are displayed
            Assert.Contains("Tag-specific Title", cut.Markup);
            Assert.Contains("author2", cut.Markup);
            var updatedInput = cut.Find(".search-input");
            Assert.Equal("csharp-tag", updatedInput.GetAttribute("value"));
        }

        [Fact]
        public async Task HomeComponent_ShouldCoalesceSearchHistory_WhenUserTypesConsecutiveQueries()
        {
            // Arrange
            var mockSearch = new MockSearchService();
            var results1 = new List<SearchResult>
            {
                new SearchResult { Id = 1, Title = "Result for EF Core", Relevance = 90.0, Metadata = JsonDocument.Parse("{\"author\":\"a\",\"upvotes\":1,\"tags\":[],\"answers\":[],\"code_snippets\":[]}") }
            };
            var results2 = new List<SearchResult>
            {
                new SearchResult { Id = 2, Title = "Result for EF Core migrations", Relevance = 90.0, Metadata = JsonDocument.Parse("{\"author\":\"a\",\"upvotes\":1,\"tags\":[],\"answers\":[],\"code_snippets\":[]}") }
            };
            mockSearch.RegisterResults("EF Core", results1);
            mockSearch.RegisterResults("EF Core migrations", results2);
            Services.AddSingleton<ISearchService>(mockSearch);

            var cut = RenderComponent<Home>();

            // Act 1: Type "EF Core"
            var input = cut.Find(".search-input");
            input.Input("EF Core");
            cut.WaitForState(() => cut.Markup.Contains("Result for EF Core"), TimeSpan.FromSeconds(2));

            // Act 2: Type "EF Core migrations"
            input.Input("EF Core migrations");
            // Wait for the second search results to appear (ensuring debounce + service call are done)
            cut.WaitForState(() => cut.Markup.Contains("Result for EF Core migrations"), TimeSpan.FromSeconds(2));

            // Act 3: Click clear search button to see history container
            var clearBtn = cut.Find(".clear-search-btn");
            await cut.InvokeAsync(() => clearBtn.Click());

            // Assert: Verify only "EF Core migrations" is in the history, and "EF Core" is not
            var buttons = cut.FindAll(".suggestion-btn");
            Assert.Single(buttons);
            Assert.Equal("EF Core migrations", buttons[0].TextContent);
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
