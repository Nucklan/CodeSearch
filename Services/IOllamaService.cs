using System.Threading.Tasks;

namespace CodeSearch.Services
{
    public interface IOllamaService
    {
        Task<float[]> GetEmbeddingAsync(string text);
    }
}
