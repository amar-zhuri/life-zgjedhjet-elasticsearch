using Microsoft.Extensions.Options;
using StackExchange.Redis;
using Zgjedhjet.Api.Models;
using Zgjedhjet.Api.Options;

namespace Zgjedhjet.Api.Services;

public sealed class RedisSuggestionStatsService(
    IConnectionMultiplexer connectionMultiplexer,
    IOptions<RedisOptions> options) : ISuggestionStatsService
{
    private readonly IConnectionMultiplexer _connectionMultiplexer = connectionMultiplexer;
    private readonly RedisOptions _options = options.Value;

    public async Task RegisterSuggestionsAsync(IReadOnlyCollection<string> komunat, CancellationToken cancellationToken = default)
    {
        var distinctKomunat = komunat
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (distinctKomunat.Length == 0)
        {
            return;
        }

        var db = _connectionMultiplexer.GetDatabase();
        var batch = db.CreateBatch();
        var tasks = new List<Task<double>>(distinctKomunat.Length);

        foreach (var komuna in distinctKomunat)
        {
            tasks.Add(batch.SortedSetIncrementAsync(_options.KomunaSuggestionStatsKey, komuna, 1));
        }

        batch.Execute();
        await Task.WhenAll(tasks).WaitAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<KomunaSugjerimStatResponse>> GetTopKomunaSuggestionsAsync(int top, CancellationToken cancellationToken = default)
    {
        var take = Math.Clamp(top, 1, 100);
        var db = _connectionMultiplexer.GetDatabase();

        var stats = await db.SortedSetRangeByRankWithScoresAsync(
            _options.KomunaSuggestionStatsKey,
            0,
            take - 1,
            Order.Descending);

        var response = new List<KomunaSugjerimStatResponse>(stats.Length);

        foreach (var item in stats)
        {
            cancellationToken.ThrowIfCancellationRequested();

            response.Add(new KomunaSugjerimStatResponse
            {
                Komuna = item.Element.ToString(),
                NrISugjerimeve = Convert.ToInt64(item.Score)
            });
        }

        return response;
    }
}
