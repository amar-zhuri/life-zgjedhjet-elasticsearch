namespace Zgjedhjet.Api.Models;

public sealed class ZgjedhjaElasticDocument
{
    public int Id { get; init; }
    public int Viti { get; init; }
    public string Komuna { get; init; } = string.Empty;
    public string Subjekti { get; init; } = string.Empty;
    public string Kandidati { get; init; } = string.Empty;
    public string? Gjinia { get; init; }
    public int Vota { get; init; }
}
