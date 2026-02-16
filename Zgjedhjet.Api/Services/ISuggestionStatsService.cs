using Zgjedhjet.Api.Models;

namespace Zgjedhjet.Api.Services;

public interface ISuggestionStatsService
{
    Task RegisterSuggestionsAsync(IReadOnlyCollection<string> komunat, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<KomunaSugjerimStatResponse>> GetTopKomunaSuggestionsAsync(int top, CancellationToken cancellationToken = default);
}
