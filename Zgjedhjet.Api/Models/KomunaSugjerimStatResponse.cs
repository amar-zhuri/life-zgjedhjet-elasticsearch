namespace Zgjedhjet.Api.Models;

public sealed class KomunaSugjerimStatResponse
{
    public string Komuna { get; init; } = string.Empty;
    public long NrISugjerimeve { get; init; }
}
