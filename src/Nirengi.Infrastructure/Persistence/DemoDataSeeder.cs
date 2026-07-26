using Microsoft.EntityFrameworkCore;
using Nirengi.Core.Entities;
using Nirengi.Core.Enums;
using Nirengi.Infrastructure.Persistence;

namespace Nirengi.Infrastructure.Persistence;

public static class DemoDataSeeder
{
    public const string ArnavutkoyCkanCode = "arnavutkoy-ckan";

    /// <summary>
    /// Yerel demo ve docker-compose için bilinen anahtar. Yalnızca hash DB'de tutulur.
    /// </summary>
    public const string DemoApiKey = "nirengi-demo-key";

    public static async Task SeedAsync(NirengiDbContext db, CancellationToken cancellationToken = default)
    {
        if (!await db.Sources.AnyAsync(s => s.Code == ArnavutkoyCkanCode, cancellationToken))
        {
            db.Sources.Add(Source.Create(
                code: ArnavutkoyCkanCode,
                name: "Arnavutköy Açık Veri (CKAN)",
                type: SourceType.Ckan,
                baseUrl: "https://acikveri.ankageo.com",
                cron: "0 * * * *",
                license: "Kaynak lisansına bakınız",
                attribution: "Arnavutköy Açık Veri Portalı — bağımsız demo atfı"));
        }

        if (!await db.Neighborhoods.AnyAsync(cancellationToken))
        {
            db.Neighborhoods.AddRange(
                Neighborhood.Create("hadimkoy", "Hadımköy", population: 45000),
                Neighborhood.Create("tayakadin", "Tayakadın", population: 12000),
                Neighborhood.Create("durusu", "Durusu", population: 8000));
        }

        if (!await db.ApiKeys.AnyAsync(cancellationToken))
        {
            db.ApiKeys.Add(ApiKey.Create("demo", DemoApiKey));
        }

        if (!await db.CatalogApps.AnyAsync(cancellationToken))
        {
            db.CatalogApps.AddRange(
                CatalogApp.Create(
                    "e-belediye",
                    "E-Belediye",
                    "Vatandaş işlemleri",
                    "https://e-hizmetler.arnavutkoy.bel.tr",
                    healthUrl: "https://e-hizmetler.arnavutkoy.bel.tr",
                    sortOrder: 10),
                CatalogApp.Create(
                    "e-imar",
                    "E-İmar",
                    "Ruhsat / OMİS",
                    "https://e-imar.arnavutkoy.bel.tr/omis",
                    healthUrl: null,
                    sortOrder: 20),
                CatalogApp.Create(
                    "kent-rehberi",
                    "Kent Rehberi",
                    "CBS / harita",
                    "https://maps.arnavutkoy.bel.tr",
                    healthUrl: null,
                    sortOrder: 30),
                CatalogApp.Create(
                    "acik-veri",
                    "Açık Veri",
                    "CKAN portal",
                    "https://acikveri.ankageo.com",
                    healthUrl: "https://acikveri.ankageo.com",
                    sortOrder: 40),
                CatalogApp.Create(
                    "nirengi-api",
                    "Nirengi API",
                    "Bu omurga",
                    "http://localhost:8080/docs",
                    healthUrl: "http://127.0.0.1:8080/health/live",
                    sortOrder: 50),
                CatalogApp.Create(
                    "hangfire",
                    "Hangfire",
                    "Arka plan işleri",
                    "http://localhost:8080/hangfire",
                    healthUrl: "http://127.0.0.1:8080/health/live",
                    sortOrder: 60));
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
