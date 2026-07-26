# Nirengi — yayına alma

Bu proje **bağımsız bir demotur**. Herhangi bir kurumun resmî ürünü değildir.

## 1) Yerel “üretim benzeri” (Docker Compose) — önerilen ilk adım

```bash
docker compose up -d --build
```

| Servis | Adres |
|--------|--------|
| API | http://localhost:8080 |
| Docs (Scalar) | http://localhost:8080/docs |
| Health | http://localhost:8080/health/ready |

İlk sync:

```bash
curl -X POST http://localhost:8080/api/v1/sources/arnavutkoy-ckan/sync \
  -H "X-Api-Key: nirengi-demo-key"
curl http://localhost:8080/api/v1/datasets
curl http://localhost:8080/api/v1/apps
```

Webhook kaydı (HMAC imzalı `sync.completed` olayları):

```bash
curl -X POST http://localhost:8080/api/v1/webhooks \
  -H "X-Api-Key: nirengi-demo-key" \
  -H "Content-Type: application/json" \
  -d "{\"name\":\"demo\",\"url\":\"https://webhook.site/...\",\"secret\":\"whsec_demo\"}"
```

Uygulama sağlık kontrolü:

```bash
curl -X POST http://localhost:8080/api/v1/apps/nirengi-api/health-check \
  -H "X-Api-Key: nirengi-demo-key"
```

Durdurma: `docker compose down` (veri volume kalır). Volume silmek için: `docker compose down -v`.

## 2) Fly.io + Neon (internet üzerinden canlı link)

### Önkoşullar
- [flyctl](https://fly.io/docs/hands-on/install-flyctl/) kurulu
- Neon hesabı → PostgreSQL connection string
- `fly auth login`

### Adımlar

```bash
# 1) Neon'dan connection string al, sonra:
fly secrets set ConnectionStrings__Nirengi="Host=...;Database=...;Username=...;Password=...;SSL Mode=Require"

# 2) Uygulamayı oluştur / deploy
fly apps create nirengi-api   # isim bossa başka seç
fly deploy -c deploy/fly.toml
```

Canlı kontrol:

```text
https://nirengi-api.fly.dev/docs
https://nirengi-api.fly.dev/health/ready
```

`min_machines_running = 1` sayesinde makine uykuya yatmaz (aylık ~$3–5).

### Ortam değişkenleri

| Değişken | Anlamı |
|----------|--------|
| `ConnectionStrings__Nirengi` | PostgreSQL |
| `Nirengi__ApplyMigrations` | `true` → açılışta migrate |
| `Nirengi__SeedDemoData` | `true` → demo kaynak/mahalle/API key/apps seed |
| `Nirengi__SyncCron` | Hangfire sync cron (varsayılan saatlik) |
| `Nirengi__HealthCheckCron` | Katalog sağlık kontrolü cron (varsayılan `*/15 * * * *`) |

## 3) GitHub Actions (opsiyonel)

Repo secrets:
- `FLY_API_TOKEN` (`fly tokens create deploy`)

Workflow: `.github/workflows/deploy.yml` — `main`/`master` push’ta Fly’a deploy.
