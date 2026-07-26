using Microsoft.EntityFrameworkCore;
using Nirengi.Core.Entities;
using Nirengi.Core.Enums;
using Nirengi.Infrastructure.Persistence;

namespace Nirengi.Infrastructure.Persistence;

public static class DemoDataSeeder
{
    public const string ArnavutkoyCkanCode = "arnavutkoy-ckan";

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

        await db.SaveChangesAsync(cancellationToken);
    }
}
