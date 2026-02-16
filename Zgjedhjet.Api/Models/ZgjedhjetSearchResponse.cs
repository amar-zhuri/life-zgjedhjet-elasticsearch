namespace Zgjedhjet.Api.Models;

public sealed class ZgjedhjetSearchResponse
{
    public long TotalRecords { get; init; }
    public double TotalVota { get; init; }
    public int Page { get; init; }
    public int PageSize { get; init; }
    public IReadOnlyList<ZgjedhjaItemResponse> TeDhenat { get; init; } = [];
    public IReadOnlyList<AgregimResponseItem> SipasKomunes { get; init; } = [];
    public IReadOnlyList<AgregimResponseItem> SipasSubjektit { get; init; } = [];
}
