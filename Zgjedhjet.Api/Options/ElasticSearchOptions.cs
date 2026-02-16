namespace Zgjedhjet.Api.Options;

public sealed class ElasticSearchOptions
{
    public string Uri { get; init; } = "http://localhost:9200";
    public string IndexName { get; init; } = "zgjedhjet";
}
