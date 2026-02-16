# Zgjedhjet API (Assignment 2)

Ky projekt implementon nje Web API ne ASP.NET Core me:
- migrim te te dhenave nga SQL ne Elasticsearch,
- lexim/filtrim/agregim nga Elasticsearch,
- sugjerim komunash (case-insensitive, accent-insensitive, prefix + fuzzy),
- statistika sugjerimesh ne Redis.

## Struktura

- `Zgjedhjet.Api/Controllers/ZgjedhjetElasticSearchController.cs`
- `Zgjedhjet.Api/Services/ElasticSearchService.cs`
- `Zgjedhjet.Api/Services/RedisSuggestionStatsService.cs`
- `Zgjedhjet.Api/Data/ZgjedhjetDbContext.cs`
- `Zgjedhjet.Api/Data/DbInitializer.cs`

## Kerkesat

- .NET SDK 10
- Docker

## Ngritja e sherbimeve

```bash
docker compose up -d
```

## Ekzekutimi i API

```bash
dotnet run --project Zgjedhjet.Api
```

API default: `http://localhost:5013` (shih `launchSettings.json`)

## Endpoint-et

### 1) POST import SQL -> Elasticsearch

```http
POST /api/ZgjedhjetElasticSearch/importo
```

### 2) GET lexim + filtrim + agregim nga Elasticsearch

Parametrat merren nga `FromForm` dhe jane opsionale:
- `viti`
- `komuna`
- `subjekti`
- `kandidati`
- `gjinia`
- `minVota`
- `maxVota`
- `page`
- `pageSize`

```http
GET /api/ZgjedhjetElasticSearch/te-dhenat
```

### 3) GET sugjerim komunash

```http
GET /api/ZgjedhjetElasticSearch/sugjero-komuna?query=pri&top=5
```

Response shembull:

```json
["Prishtine", "Prizren"]
```

### 4) GET statistika komunash me te sugjeruara (Redis)

```http
GET /api/ZgjedhjetElasticSearch/statistika-komuna?top=10
```

Response shembull:

```json
[
  {
    "komuna": "Prishtine",
    "nrISugjerimeve": 12
  },
  {
    "komuna": "Prizren",
    "nrISugjerimeve": 8
  }
]
```

## Testim i shpejte me script

```bash
bash scripts/smoke-test.sh
```

Ky script:
- ngre Docker dependencies,
- nis API,
- ben importin,
- teston endpoint-et kryesore.
