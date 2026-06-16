using Microsoft.AspNetCore.Mvc;
using CodeSearch.Services;
using CodeSearch.Models;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace CodeSearch.Controller
{
    [ApiController]
    [Route("api/[controller]")]
    public class SearchController : ControllerBase
    {
        private readonly ISearchService _searchService;
        private readonly ILogger<SearchController> _logger;

        public SearchController(ISearchService searchService, ILogger<SearchController> logger)
        {
            _searchService = searchService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<ActionResult<List<SearchResult>>> Search([FromQuery] string q)
        {
            _logger.LogInformation("API Search requested for: '{Query}'", q);
            
            if (string.IsNullOrWhiteSpace(q))
            {
                _logger.LogWarning("API Search bad request: query is empty.");
                return BadRequest("Query string cannot be empty.");
            }

            try
            {
                var results = await _searchService.SearchAsync(q);
                _logger.LogInformation("API Search completed. Returned {Count} results.", results.Count);
                return Ok(results);
            }
            catch (System.Exception ex)
            {
                _logger.LogError(ex, "API Search failed for query: '{Query}'", q);
                return StatusCode(500, "An internal error occurred during search.");
            }
        }
    }
}
