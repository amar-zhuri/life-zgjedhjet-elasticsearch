using Zgjedhjet.Api.Models;

namespace Zgjedhjet.Api.Services;

public interface IElasticSearchService
{
    Task<ImportResultResponse> ImportAsync(IReadOnlyCollection<ZgjedhjaRecord> records, CancellationToken cancellationToken = default);
    Task<ZgjedhjetSearchResponse> SearchAsync(ZgjedhjetFilterRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<string>> SuggestKomunatAsync(string query, int top, CancellationToken cancellationToken = default);
}
