using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Zgjedhjet.Api.Models;
using Zgjedhjet.Api.Options;

namespace Zgjedhjet.Api.Services;

public sealed class ElasticSearchService(
    HttpClient httpClient,
    IOptions<ElasticSearchOptions> options,
    ILogger<ElasticSearchService> logger) : IElasticSearchService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly HttpClient _httpClient = httpClient;
    private readonly ElasticSearchOptions _options = options.Value;
    private readonly ILogger<ElasticSearchService> _logger = logger;

    private readonly SemaphoreSlim _indexLock = new(1, 1);
    private bool _indexEnsured;

    public async Task<ImportResultResponse> ImportAsync(IReadOnlyCollection<ZgjedhjaRecord> records, CancellationToken cancellationToken = default)
    {
        await EnsureIndexAsync(cancellationToken);
        await ClearIndexAsync(cancellationToken);

        if (records.Count == 0)
        {
            return new ImportResultResponse
            {
                TotalNeSql = 0,
                TeIndexuaraMeSukses = 0,
                TeDeshtuara = 0
            };
        }

        var payload = new StringBuilder();

        foreach (var record in records)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var action = JsonSerializer.Serialize(new
            {
                index = new
                {
                    _index = _options.IndexName,
                    _id = record.Id
                }
            }, JsonOptions);

            var document = JsonSerializer.Serialize(MapToDocument(record), JsonOptions);
            payload.AppendLine(action);
            payload.AppendLine(document);
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "_bulk?refresh=true")
        {
            Content = new StringContent(payload.ToString(), Encoding.UTF8, "application/x-ndjson")
        };

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);

        using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var json = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

        var items = json.RootElement.GetProperty("items");
        var success = 0;
        var failed = 0;

        foreach (var item in items.EnumerateArray())
        {
            var indexResult = item.GetProperty("index");
            var status = indexResult.GetProperty("status").GetInt32();

            if (status >= 200 && status <= 299)
            {
                success++;
            }
            else
            {
                failed++;
            }
        }

        return new ImportResultResponse
        {
            TotalNeSql = records.Count,
            TeIndexuaraMeSukses = success,
            TeDeshtuara = failed
        };
    }

    public async Task<ZgjedhjetSearchResponse> SearchAsync(ZgjedhjetFilterRequest request, CancellationToken cancellationToken = default)
    {
        await EnsureIndexAsync(cancellationToken);

        var page = request.Page.GetValueOrDefault(1);
        if (page < 1)
        {
            page = 1;
        }

        var pageSize = request.PageSize.GetValueOrDefault(100);
        pageSize = Math.Clamp(pageSize, 1, 500);

        var from = (page - 1) * pageSize;

        var filters = BuildFilters(request);
        var query = filters.Count > 0
            ? new Dictionary<string, object>
            {
                ["bool"] = new Dictionary<string, object>
                {
                    ["filter"] = filters
                }
            }
            : new Dictionary<string, object>
            {
                ["match_all"] = new Dictionary<string, object>()
            };

        var payload = new Dictionary<string, object>
        {
            ["from"] = from,
            ["size"] = pageSize,
            ["sort"] = new object[]
            {
                new Dictionary<string, object>
                {
                    ["vota"] = new Dictionary<string, object>
                    {
                        ["order"] = "desc"
                    }
                }
            },
            ["query"] = query,
            ["aggs"] = new Dictionary<string, object>
            {
                ["total_vota"] = new Dictionary<string, object>
                {
                    ["sum"] = new Dictionary<string, object>
                    {
                        ["field"] = "vota"
                    }
                },
                ["sipas_komunes"] = new Dictionary<string, object>
                {
                    ["terms"] = new Dictionary<string, object>
                    {
                        ["field"] = "komuna",
                        ["size"] = 1000
                    },
                    ["aggs"] = new Dictionary<string, object>
                    {
                        ["total_vota"] = new Dictionary<string, object>
                        {
                            ["sum"] = new Dictionary<string, object>
                            {
                                ["field"] = "vota"
                            }
                        }
                    }
                },
                ["sipas_subjektit"] = new Dictionary<string, object>
                {
                    ["terms"] = new Dictionary<string, object>
                    {
                        ["field"] = "subjekti",
                        ["size"] = 1000
                    },
                    ["aggs"] = new Dictionary<string, object>
                    {
                        ["total_vota"] = new Dictionary<string, object>
                        {
                            ["sum"] = new Dictionary<string, object>
                            {
                                ["field"] = "vota"
                            }
                        }
                    }
                }
            }
        };

        using var response = await _httpClient.PostAsync(
            $"{_options.IndexName}/_search",
            CreateJsonContent(payload),
            cancellationToken);

        await EnsureSuccessAsync(response, cancellationToken);

        using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var json = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

        var root = json.RootElement;
        var hits = root.GetProperty("hits");
        var totalRecords = hits.GetProperty("total").GetProperty("value").GetInt64();

        var records = new List<ZgjedhjaItemResponse>();
        foreach (var hit in hits.GetProperty("hits").EnumerateArray())
        {
            var source = hit.GetProperty("_source");
            records.Add(new ZgjedhjaItemResponse
            {
                Id = GetInt(source, "id"),
                Viti = GetInt(source, "viti"),
                Komuna = GetString(source, "komuna"),
                Subjekti = GetString(source, "subjekti"),
                Kandidati = GetString(source, "kandidati"),
                Gjinia = GetNullableString(source, "gjinia"),
                Vota = GetInt(source, "vota")
            });
        }

        var aggs = root.GetProperty("aggregations");
        var totalVota = aggs.GetProperty("total_vota").GetProperty("value").GetDouble();

        return new ZgjedhjetSearchResponse
        {
            TotalRecords = totalRecords,
            TotalVota = totalVota,
            Page = page,
            PageSize = pageSize,
            TeDhenat = records,
            SipasKomunes = ParseTermsAggregation(aggs, "sipas_komunes"),
            SipasSubjektit = ParseTermsAggregation(aggs, "sipas_subjektit")
        };
    }

    public async Task<IReadOnlyList<string>> SuggestKomunatAsync(string query, int top, CancellationToken cancellationToken = default)
    {
        await EnsureIndexAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(query))
        {
            return [];
        }

        var take = Math.Clamp(top, 1, 20);
        var text = query.Trim();

        var payload = new Dictionary<string, object>
        {
            ["size"] = 0,
            ["query"] = new Dictionary<string, object>
            {
                ["bool"] = new Dictionary<string, object>
                {
                    ["should"] = new object[]
                    {
                        new Dictionary<string, object>
                        {
                            ["match_phrase_prefix"] = new Dictionary<string, object>
                            {
                                ["komuna.text"] = new Dictionary<string, object>
                                {
                                    ["query"] = text
                                }
                            }
                        },
                        new Dictionary<string, object>
                        {
                            ["match"] = new Dictionary<string, object>
                            {
                                ["komuna.text"] = new Dictionary<string, object>
                                {
                                    ["query"] = text,
                                    ["fuzziness"] = "AUTO"
                                }
                            }
                        }
                    },
                    ["minimum_should_match"] = 1
                }
            },
            ["aggs"] = new Dictionary<string, object>
            {
                ["komuna_suggest"] = new Dictionary<string, object>
                {
                    ["terms"] = new Dictionary<string, object>
                    {
                        ["field"] = "komuna",
                        ["size"] = take
                    }
                }
            }
        };

        using var response = await _httpClient.PostAsync(
            $"{_options.IndexName}/_search",
            CreateJsonContent(payload),
            cancellationToken);

        await EnsureSuccessAsync(response, cancellationToken);

        using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var json = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

        var komunat = new List<string>();
        var buckets = json.RootElement
            .GetProperty("aggregations")
            .GetProperty("komuna_suggest")
            .GetProperty("buckets");

        foreach (var bucket in buckets.EnumerateArray())
        {
            var komuna = GetString(bucket, "key");
            if (!string.IsNullOrWhiteSpace(komuna))
            {
                komunat.Add(komuna);
            }
        }

        return komunat;
    }

    private async Task EnsureIndexAsync(CancellationToken cancellationToken)
    {
        if (_indexEnsured)
        {
            return;
        }

        await _indexLock.WaitAsync(cancellationToken);
        try
        {
            if (_indexEnsured)
            {
                return;
            }

            using var headRequest = new HttpRequestMessage(HttpMethod.Head, _options.IndexName);
            using var headResponse = await _httpClient.SendAsync(headRequest, cancellationToken);

            if (headResponse.StatusCode == HttpStatusCode.NotFound)
            {
                var indexPayload = new
                {
                    settings = new
                    {
                        analysis = new
                        {
                            analyzer = new
                            {
                                sq_search_analyzer = new
                                {
                                    tokenizer = "standard",
                                    filter = new[] { "lowercase", "asciifolding" }
                                }
                            }
                        }
                    },
                    mappings = new
                    {
                        properties = new
                        {
                            id = new { type = "integer" },
                            viti = new { type = "integer" },
                            komuna = new
                            {
                                type = "keyword",
                                fields = new
                                {
                                    text = new
                                    {
                                        type = "text",
                                        analyzer = "sq_search_analyzer"
                                    }
                                }
                            },
                            subjekti = new
                            {
                                type = "keyword",
                                fields = new
                                {
                                    text = new
                                    {
                                        type = "text",
                                        analyzer = "sq_search_analyzer"
                                    }
                                }
                            },
                            kandidati = new
                            {
                                type = "keyword",
                                fields = new
                                {
                                    text = new
                                    {
                                        type = "text",
                                        analyzer = "sq_search_analyzer"
                                    }
                                }
                            },
                            gjinia = new { type = "keyword" },
                            vota = new { type = "integer" }
                        }
                    }
                };

                using var createResponse = await _httpClient.PutAsync(
                    _options.IndexName,
                    CreateJsonContent(indexPayload),
                    cancellationToken);

                await EnsureSuccessAsync(createResponse, cancellationToken);
                _logger.LogInformation("Elasticsearch index {IndexName} u krijua.", _options.IndexName);
            }
            else
            {
                await EnsureSuccessAsync(headResponse, cancellationToken);
            }

            _indexEnsured = true;
        }
        finally
        {
            _indexLock.Release();
        }
    }

    private async Task ClearIndexAsync(CancellationToken cancellationToken)
    {
        var deletePayload = new Dictionary<string, object>
        {
            ["query"] = new Dictionary<string, object>
            {
                ["match_all"] = new Dictionary<string, object>()
            }
        };

        using var response = await _httpClient.PostAsync(
            $"{_options.IndexName}/_delete_by_query?refresh=true&conflicts=proceed",
            CreateJsonContent(deletePayload),
            cancellationToken);

        await EnsureSuccessAsync(response, cancellationToken);
    }

    private static ZgjedhjaElasticDocument MapToDocument(ZgjedhjaRecord record)
    {
        return new ZgjedhjaElasticDocument
        {
            Id = record.Id,
            Viti = record.Viti,
            Komuna = record.Komuna,
            Subjekti = record.Subjekti,
            Kandidati = record.Kandidati,
            Gjinia = record.Gjinia,
            Vota = record.Vota
        };
    }

    private static List<Dictionary<string, object>> BuildFilters(ZgjedhjetFilterRequest request)
    {
        var filters = new List<Dictionary<string, object>>();

        if (request.Viti.HasValue)
        {
            filters.Add(new Dictionary<string, object>
            {
                ["term"] = new Dictionary<string, object>
                {
                    ["viti"] = request.Viti.Value
                }
            });
        }

        AddTextFilter(filters, "komuna.text", request.Komuna);
        AddTextFilter(filters, "subjekti.text", request.Subjekti);
        AddTextFilter(filters, "kandidati.text", request.Kandidati);

        if (!string.IsNullOrWhiteSpace(request.Gjinia))
        {
            filters.Add(new Dictionary<string, object>
            {
                ["term"] = new Dictionary<string, object>
                {
                    ["gjinia"] = request.Gjinia.Trim()
                }
            });
        }

        if (request.MinVota.HasValue || request.MaxVota.HasValue)
        {
            var range = new Dictionary<string, object>();
            if (request.MinVota.HasValue)
            {
                range["gte"] = request.MinVota.Value;
            }

            if (request.MaxVota.HasValue)
            {
                range["lte"] = request.MaxVota.Value;
            }

            filters.Add(new Dictionary<string, object>
            {
                ["range"] = new Dictionary<string, object>
                {
                    ["vota"] = range
                }
            });
        }

        return filters;
    }

    private static void AddTextFilter(List<Dictionary<string, object>> filters, string field, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        filters.Add(new Dictionary<string, object>
        {
            ["match"] = new Dictionary<string, object>
            {
                [field] = new Dictionary<string, object>
                {
                    ["query"] = value.Trim(),
                    ["operator"] = "and"
                }
            }
        });
    }

    private static StringContent CreateJsonContent(object payload)
    {
        return new StringContent(JsonSerializer.Serialize(payload, JsonOptions), Encoding.UTF8, "application/json");
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        throw new HttpRequestException(
            $"Elasticsearch request failed ({(int)response.StatusCode}): {body}",
            null,
            response.StatusCode);
    }

    private static IReadOnlyList<AgregimResponseItem> ParseTermsAggregation(JsonElement aggregations, string aggregationName)
    {
        if (!aggregations.TryGetProperty(aggregationName, out var aggregationElement) ||
            !aggregationElement.TryGetProperty("buckets", out var bucketsElement))
        {
            return [];
        }

        var items = new List<AgregimResponseItem>();

        foreach (var bucket in bucketsElement.EnumerateArray())
        {
            items.Add(new AgregimResponseItem
            {
                Vlera = GetString(bucket, "key"),
                NrRezultateve = GetLong(bucket, "doc_count"),
                TotalVota = GetDouble(bucket.GetProperty("total_vota"), "value")
            });
        }

        return items;
    }

    private static string GetString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var value))
        {
            return string.Empty;
        }

        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString() ?? string.Empty,
            JsonValueKind.Number => value.GetRawText(),
            _ => string.Empty
        };
    }

    private static string? GetNullableString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var value))
        {
            return null;
        }

        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Null => null,
            _ => value.GetRawText()
        };
    }

    private static int GetInt(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var value))
        {
            return 0;
        }

        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var parsed))
        {
            return parsed;
        }

        return 0;
    }

    private static long GetLong(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var value))
        {
            return 0;
        }

        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out var parsed))
        {
            return parsed;
        }

        return 0;
    }

    private static double GetDouble(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var value))
        {
            return 0;
        }

        if (value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out var parsed))
        {
            return parsed;
        }

        return 0;
    }
}
