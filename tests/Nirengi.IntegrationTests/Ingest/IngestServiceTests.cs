using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Nirengi.Core.Connectors;
using Nirengi.Core.Entities;
using Nirengi.Core.Enums;
using Nirengi.Core.Webhooks;
using Nirengi.Infrastructure;
using Nirengi.Infrastructure.Ingest;
using Nirengi.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace Nirengi.IntegrationTests.Ingest;

public sealed class IngestServiceTests : IAsyncLifetime
{
    private PostgreSqlContainer? _postgres;

    public async Task InitializeAsync()
    {
        if (!IsDockerAvailable())
            return;

        _postgres = new PostgreSqlBuilder()
            .WithImage("postgres:17-alpine")
            .WithDatabase("nirengi_test")
            .WithUsername("nirengi")
            .WithPassword("nirengi")
            .Build();

        await _postgres.StartAsync();
    }

    public async Task DisposeAsync()
    {
        if (_postgres is not null)
            await _postgres.DisposeAsync();
    }

    [SkippableFact]
    public async Task Sync_IkiKezAyniVeri_TekKayitKalir_IkincisiSkipOlur()
    {
        Skip.If(_postgres is null, "Docker Desktop çalışmıyor — Testcontainers atlandı.");

        await using var db = CreateDbContext();
        await db.Database.MigrateAsync();

        var source = Source.Create(
            "test-ckan",
            "Test CKAN",
            SourceType.Ckan,
            "https://example.test",
            "0 * * * *");
        db.Sources.Add(source);
        await db.SaveChangesAsync();

        var fetch = new ConnectorFetchResult
        {
            Datasets =
            [
                new NormalizedDataset
                {
                    Code = "kultur-sanat",
                    Title = "Kultur",
                    Description = "desc",
                    Category = "kultur",
                    License = "cc-by",
                    Items =
                    [
                        new NormalizedItem
                        {
                            ExternalId = "res-1",
                            Title = "Excel",
                            Summary = "özet",
                            Category = "kultur",
                            PayloadJson = """{"id":"res-1","name":"file.xlsx"}"""
                        }
                    ]
                }
            ]
        };

        var resolver = new ConnectorResolver([new FixedConnector(fetch)]);
        var ingest = new IngestService(db, resolver, NoopWebhooks.Instance, NullLogger<IngestService>.Instance);

        var first = await ingest.SyncAsync(source.Id);
        var second = await ingest.SyncAsync(source.Id);

        Assert.Equal(SourceRunStatus.Succeeded, first.Status);
        Assert.Equal(1, first.ItemsFetched);
        Assert.Equal(1, first.ItemsUpserted);
        Assert.Equal(0, first.ItemsSkipped);

        Assert.Equal(SourceRunStatus.Succeeded, second.Status);
        Assert.Equal(1, second.ItemsFetched);
        Assert.Equal(0, second.ItemsUpserted);
        Assert.Equal(1, second.ItemsSkipped);

        Assert.Equal(1, await db.Records.CountAsync());
        Assert.Equal(1, await db.Datasets.CountAsync());
        Assert.Equal(2, await db.SourceRuns.CountAsync());
    }

    [SkippableFact]
    public async Task Sync_IcerikDegisirse_UpsertOlur()
    {
        Skip.If(_postgres is null, "Docker Desktop çalışmıyor — Testcontainers atlandı.");

        await using var db = CreateDbContext();
        await db.Database.MigrateAsync();

        var source = Source.Create("test-ckan", "Test", SourceType.Ckan, "https://example.test", "0 * * * *");
        db.Sources.Add(source);
        await db.SaveChangesAsync();

        var v1 = BuildFetch("""{"id":"res-1","v":1}""");
        var v2 = BuildFetch("""{"id":"res-1","v":2}""");

        var ingest1 = new IngestService(db, new ConnectorResolver([new FixedConnector(v1)]), NoopWebhooks.Instance, NullLogger<IngestService>.Instance);
        var ingest2 = new IngestService(db, new ConnectorResolver([new FixedConnector(v2)]), NoopWebhooks.Instance, NullLogger<IngestService>.Instance);

        await ingest1.SyncAsync(source.Id);
        var second = await ingest2.SyncAsync(source.Id);

        Assert.Equal(1, second.ItemsUpserted);
        Assert.Equal(0, second.ItemsSkipped);
        Assert.Equal(1, await db.Records.CountAsync());

        var record = await db.Records.SingleAsync();
        Assert.Contains("\"v\":2", record.PayloadJson);
    }

    private NirengiDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<NirengiDbContext>()
            .UseNpgsql(_postgres!.GetConnectionString())
            .Options;
        return new NirengiDbContext(options);
    }

    private static ConnectorFetchResult BuildFetch(string payload) => new()
    {
        Datasets =
        [
            new NormalizedDataset
            {
                Code = "ds-1",
                Title = "Dataset",
                Items =
                [
                    new NormalizedItem
                    {
                        ExternalId = "res-1",
                        Title = "Item",
                        PayloadJson = payload
                    }
                ]
            }
        ]
    };

    private static bool IsDockerAvailable()
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "docker",
                Arguments = "info",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var process = Process.Start(psi);
            if (process is null)
                return false;
            if (!process.WaitForExit(8000))
            {
                try { process.Kill(entireProcessTree: true); } catch { /* ignore */ }
                return false;
            }
            return process.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }

    private sealed class FixedConnector(ConnectorFetchResult result) : ISourceConnector
    {
        public SourceType Type => SourceType.Ckan;

        public Task<ConnectorFetchResult> FetchAsync(Source source, CancellationToken cancellationToken = default)
            => Task.FromResult(result);
    }

    private sealed class NoopWebhooks : IWebhookDispatcher
    {
        public static NoopWebhooks Instance { get; } = new();

        public Task DispatchSyncCompletedAsync(Source source, SourceRun run, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }
}
