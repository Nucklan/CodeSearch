using Microsoft.AspNetCore.Mvc;
using CodeSearch.Services;
using CodeSearch.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CodeSearch.Controller
{
    [ApiController]
    [Route("api/[controller]")]
    public class SearchController : ControllerBase
    {
        private readonly ISearchService _searchService;

        public SearchController(ISearchService searchService)
        {
            _searchService = searchService;
        }

        [HttpGet]
        public async Task<ActionResult<List<SearchResult>>> Search([FromQuery] string q)
        {
            if (string.IsNullOrWhiteSpace(q))
            {
                return BadRequest("Query string cannot be empty.");
            }

            var results = await _searchService.SearchAsync(q);
            return Ok(results);
        }
    }
}
