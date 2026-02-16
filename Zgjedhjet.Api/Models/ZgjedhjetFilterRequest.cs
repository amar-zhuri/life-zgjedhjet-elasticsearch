namespace Zgjedhjet.Api.Models;

public sealed class ZgjedhjetFilterRequest
{
    public int? Viti { get; init; }
    public string? Komuna { get; init; }
    public string? Subjekti { get; init; }
    public string? Kandidati { get; init; }
    public string? Gjinia { get; init; }
    public int? MinVota { get; init; }
    public int? MaxVota { get; init; }
    public int? Page { get; init; }
    public int? PageSize { get; init; }
}
