namespace Zgjedhjet.Api.Options;

public sealed class RedisOptions
{
    public string ConnectionString { get; init; } = "localhost:6379,abortConnect=false";
    public string KomunaSuggestionStatsKey { get; init; } = "zgjedhjet:suggestions:komuna";
}
