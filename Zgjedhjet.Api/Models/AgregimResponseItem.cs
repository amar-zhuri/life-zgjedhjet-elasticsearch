namespace Zgjedhjet.Api.Models;

public sealed class AgregimResponseItem
{
    public string Vlera { get; init; } = string.Empty;
    public long NrRezultateve { get; init; }
    public double TotalVota { get; init; }
}
