# Nirengi

Kent verisi için tek kapı: açık veri kaynaklarını toplayan, zenginleştiren ve tek REST API'den yayınlayan .NET entegrasyon platformu.

> **Bağımsız demo projesidir.** Herhangi bir kurumun resmî ürünü değildir ve hiçbir kurumla bağlantısı yoktur. Yalnızca herkese açık, lisanslı açık veri kaynakları kullanır.

## Ne işe yarar?

Dağınık açık veriyi tek omurgada toplar; hem insan (portal / MyApps tarzı katalog) hem yazılım (REST API, webhook, widget) oradan kullanır.

## Teknoloji

| Katman | Seçim | Neden |
|--------|--------|--------|
| Runtime | .NET 9 | Makinede kurulu, modern, savunulabilir |
| DB | PostgreSQL 17 | JSONB + full-text search |
| API | ASP.NET Core Minimal API | İnce, test edilebilir endpoint'ler |
| UI | Blazor WebAssembly | Tek dil; API'yi HTTP ile tüketür |
| Test | xUnit + Testcontainers | Gerçek DB'ye karşı test |
| Docs | OpenAPI + Scalar | `/docs` üzerinden canlı deneme |

## Çözüm yapısı

```
src/
  Nirengi.Core/            Domain + arayüzler (dış bağımlılık yok)
  Nirengi.Infrastructure/  EF, konnektörler, arka plan işleri
  Nirengi.Api/             HTTP API
  Nirengi.Web/             Blazor portal
tests/
  Nirengi.UnitTests/
  Nirengi.IntegrationTests/
```

## Yerel çalıştırma (Docker — önerilen)

```bash
docker compose up -d --build
```

| Ne | Adres |
|----|--------|
| API | http://localhost:8080 |
| Docs | http://localhost:8080/docs |
| Ready | http://localhost:8080/health/ready |

**Auth:** Public GET’ler açıktır. Sync, webhook yönetimi ve uygulama sağlık kontrolü `X-Api-Key` (veya `Authorization: Bearer`) ister. Demo seed anahtarı: `nirengi-demo-key` (yalnızca hash DB’de).

```bash
# İlk senkron (Arnavutköy açık veri)
curl -X POST http://localhost:8080/api/v1/sources/arnavutkoy-ckan/sync \
  -H "X-Api-Key: nirengi-demo-key"
curl http://localhost:8080/api/v1/datasets
curl http://localhost:8080/api/v1/apps
```

Geliştirme modu (hot reload):

```bash
docker compose up -d postgres
dotnet run --project src/Nirengi.Api
dotnet test
```

Yayın detayları: [docs/DEPLOYMENT.md](docs/DEPLOYMENT.md)

## Yol haritası

- [x] Solution iskeleti
- [x] Domain modeli + EF Core + migration
- [x] CKAN konnektörü + WireMock testleri
- [x] Ingest pipeline (idempotent upsert) + Testcontainers
- [x] Public read API + OpenAPI/Scalar + ETag + ProblemDetails
- [x] Docker Compose ile çalışır yayın (localhost:8080)
- [ ] Fly.io / Neon genel internet linki (hesap + `fly deploy`)
- [x] Hangfire zamanlanmış sync + dashboard (`/hangfire`)
- [x] Blazor portal (özet, uygulamalar, kaynaklar, veri)
- [x] API key, webhook, uygulama sağlık kontrolü (DB)

## Demo

- **Yerel canlı:** http://localhost:8080/docs  
- İnternet linki: Fly hesabı açılınca README'ye eklenecek.
