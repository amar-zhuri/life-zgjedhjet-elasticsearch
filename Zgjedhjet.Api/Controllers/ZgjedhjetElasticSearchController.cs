using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;
using Zgjedhjet.Api.Data;
using Zgjedhjet.Api.Models;
using Zgjedhjet.Api.Services;

namespace Zgjedhjet.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class ZgjedhjetElasticSearchController(
    ZgjedhjetDbContext dbContext,
    IElasticSearchService elasticSearchService,
    ISuggestionStatsService suggestionStatsService,
    ILogger<ZgjedhjetElasticSearchController> logger) : ControllerBase
{
    private readonly ZgjedhjetDbContext _dbContext = dbContext;
    private readonly IElasticSearchService _elasticSearchService = elasticSearchService;
    private readonly ISuggestionStatsService _suggestionStatsService = suggestionStatsService;
    private readonly ILogger<ZgjedhjetElasticSearchController> _logger = logger;

    [HttpPost("importo")]
    [ProducesResponseType(typeof(ImportResultResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> ImportoNeElasticSearch(CancellationToken cancellationToken)
    {
        try
        {
            var records = await _dbContext.Zgjedhjet.AsNoTracking().ToListAsync(cancellationToken);

            if (records.Count == 0)
            {
                return NotFound(new { message = "Nuk u gjet asnje rekord ne databazen SQL." });
            }

            var result = await _elasticSearchService.ImportAsync(records, cancellationToken);
            return Ok(result);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Deshtoi importimi ne Elasticsearch.");
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                message = "Elasticsearch nuk eshte i qasshem.",
                detail = ex.Message
            });
        }
    }

    [HttpGet("te-dhenat")]
    [ProducesResponseType(typeof(ZgjedhjetSearchResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> MerrTeDhenatNgaElasticSearch([FromForm] ZgjedhjetFilterRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _elasticSearchService.SearchAsync(request, cancellationToken);
            return Ok(result);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Deshtoi leximi i te dhenave nga Elasticsearch.");
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                message = "Elasticsearch nuk eshte i qasshem.",
                detail = ex.Message
            });
        }
    }

    [HttpGet("sugjero-komuna")]
    [ProducesResponseType(typeof(IReadOnlyList<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> SugjeroKomuna(
        [FromQuery] string? query,
        [FromQuery] int top = 5,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return Ok(Array.Empty<string>());
        }

        try
        {
            var komunat = await _elasticSearchService.SuggestKomunatAsync(query, top, cancellationToken);

            if (komunat.Count > 0)
            {
                await _suggestionStatsService.RegisterSuggestionsAsync(komunat, cancellationToken);
            }

            return Ok(komunat);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Deshtoi sugjerimi i komunave nga Elasticsearch.");
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                message = "Elasticsearch nuk eshte i qasshem.",
                detail = ex.Message
            });
        }
        catch (RedisConnectionException ex)
        {
            _logger.LogError(ex, "Deshtoi ruajtja e statistikave ne Redis.");
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                message = "Redis nuk eshte i qasshem.",
                detail = ex.Message
            });
        }
    }

    [HttpGet("statistika-komuna")]
    [ProducesResponseType(typeof(IReadOnlyList<KomunaSugjerimStatResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> MerrStatistikaKomunash([FromQuery] int top = 10, CancellationToken cancellationToken = default)
    {
        try
        {
            var stats = await _suggestionStatsService.GetTopKomunaSuggestionsAsync(top, cancellationToken);
            return Ok(stats);
        }
        catch (RedisConnectionException ex)
        {
            _logger.LogError(ex, "Deshtoi leximi i statistikave nga Redis.");
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                message = "Redis nuk eshte i qasshem.",
                detail = ex.Message
            });
        }
    }
}
