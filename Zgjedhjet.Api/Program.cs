using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using Zgjedhjet.Api.Data;
using Zgjedhjet.Api.Options;
using Zgjedhjet.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<ElasticSearchOptions>(builder.Configuration.GetSection("ElasticSearch"));
builder.Services.Configure<RedisOptions>(builder.Configuration.GetSection("Redis"));

builder.Services.AddDbContext<ZgjedhjetDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Sqlite")));

builder.Services.AddHttpClient<IElasticSearchService, ElasticSearchService>((serviceProvider, client) =>
{
    var elasticOptions = serviceProvider.GetRequiredService<IOptions<ElasticSearchOptions>>().Value;

    var baseUri = elasticOptions.Uri.TrimEnd('/') + "/";
    client.BaseAddress = new Uri(baseUri);
    client.Timeout = TimeSpan.FromSeconds(30);
});

builder.Services.AddSingleton<IConnectionMultiplexer>(serviceProvider =>
{
    var redisOptions = serviceProvider.GetRequiredService<IOptions<RedisOptions>>().Value;
    return ConnectionMultiplexer.Connect(redisOptions.ConnectionString);
});

builder.Services.AddScoped<ISuggestionStatsService, RedisSuggestionStatsService>();

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.MapControllers();

await DbInitializer.SeedAsync(app.Services);

app.Run();
