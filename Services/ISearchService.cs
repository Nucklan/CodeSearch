using System.Collections.Generic;
using System.Threading.Tasks;
using CodeSearch.Models;

namespace CodeSearch.Services
{
    public interface ISearchService
    {
        Task<List<SearchResult>> SearchAsync(string queryText);
        Task SeedDatabaseAsync();
    }
}
