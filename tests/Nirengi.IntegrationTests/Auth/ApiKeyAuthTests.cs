using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nirengi.Core.Auth;
using Nirengi.Core.Entities;
using Nirengi.Infrastructure.Auth;
using Nirengi.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace Nirengi.IntegrationTests.Auth;

public sealed class ApiKeyAuthTests : IAsyncLifetime
{
    private PostgreSqlContainer? _postgres;

    public async Task InitializeAsync()
    {
        if (!IsDockerAvailable())
            return;

        _postgres = new PostgreSqlBuilder()
            .WithImage("postgres:17-alpine")
            .WithDatabase("nirengi_auth_test")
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
    public async Task Validator_HashEslesince_True_LastUsedGuncellenir()
    {
        Skip.If(_postgres is null, "Docker Desktop çalışmıyor — Testcontainers atlandı.");

        await using var db = CreateDb();
        await db.Database.MigrateAsync();

        const string raw = "test-api-key-abc";
        db.ApiKeys.Add(ApiKey.Create("integration", raw));
        await db.SaveChangesAsync();

        var validator = new ApiKeyValidator(db);
        Assert.True(await validator.ValidateAsync(raw));
        Assert.False(await validator.ValidateAsync("wrong-key"));

        var stored = await db.ApiKeys.SingleAsync();
        Assert.NotNull(stored.LastUsedAt);
    }

    [SkippableFact]
    public async Task RequireApiKeyFilter_GecerliAnahtar_NextCagirilir()
    {
        Skip.If(_postgres is null, "Docker Desktop çalışmıyor — Testcontainers atlandı.");

        await using var db = CreateDb();
        await db.Database.MigrateAsync();
        db.ApiKeys.Add(ApiKey.Create("filter", "filter-key-1"));
        await db.SaveChangesAsync();

        var services = new ServiceCollection();
        services.AddSingleton(db);
        services.AddScoped<IApiKeyValidator, ApiKeyValidator>();
        await using var provider = services.BuildServiceProvider();

        var http = new DefaultHttpContext { RequestServices = provider };
        http.Request.Headers[RequireApiKeyFilter.HeaderName] = "filter-key-1";

        var filter = new RequireApiKeyFilter();
        var called = false;
        var context = new DefaultEndpointFilterInvocationContext(http);

        var result = await filter.InvokeAsync(context, _ =>
        {
            called = true;
            return ValueTask.FromResult<object?>(Results.Ok());
        });

        Assert.True(called);
        Assert.IsAssignableFrom<IResult>(result);
    }

    [SkippableFact]
    public async Task RequireApiKeyFilter_AnahtarYok_401()
    {
        Skip.If(_postgres is null, "Docker Desktop çalışmıyor — Testcontainers atlandı.");

        await using var db = CreateDb();
        await db.Database.MigrateAsync();

        var services = new ServiceCollection();
        services.AddSingleton(db);
        services.AddScoped<IApiKeyValidator, ApiKeyValidator>();
        await using var provider = services.BuildServiceProvider();

        var http = new DefaultHttpContext { RequestServices = provider };
        var filter = new RequireApiKeyFilter();
        var context = new DefaultEndpointFilterInvocationContext(http);

        var result = await filter.InvokeAsync(context, _ => ValueTask.FromResult<object?>(Results.Ok()));

        Assert.IsAssignableFrom<IResult>(result);
        var problem = Assert.IsType<Microsoft.AspNetCore.Http.HttpResults.ProblemHttpResult>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, problem.StatusCode);
    }

    private NirengiDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<NirengiDbContext>()
            .UseNpgsql(_postgres!.GetConnectionString())
            .Options;
        return new NirengiDbContext(options);
    }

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
}
