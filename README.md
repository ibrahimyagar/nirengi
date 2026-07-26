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
| Test | xUnit (+ sonra Testcontainers) | Gerçek DB'ye karşı test |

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

## Yerel çalıştırma

```bash
# PostgreSQL
docker compose up -d

# API
dotnet run --project src/Nirengi.Api

# Testler
dotnet test
```

## Yol haritası

- [x] Solution iskeleti
- [x] Domain modeli + EF Core + migration
- [x] CKAN konnektörü + WireMock testleri
- [x] Ingest pipeline (idempotent upsert) + Testcontainers
- [x] Public read API + OpenAPI/Scalar + ETag + ProblemDetails
- [ ] Canlı deploy
- [ ] Blazor portal + uygulama kataloğu
- [ ] API key, webhook, zengin testler + CI

## Demo

(Canlı link 1. hafta sonunda eklenecek.)
