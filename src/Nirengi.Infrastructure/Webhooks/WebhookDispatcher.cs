using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Nirengi.Core.Entities;
using Nirengi.Core.Hashing;
using Nirengi.Core.Webhooks;
using Nirengi.Infrastructure.Persistence;

namespace Nirengi.Infrastructure.Webhooks;

public sealed class WebhookDispatcher(
    NirengiDbContext db,
    IHttpClientFactory httpClientFactory,
    ILogger<WebhookDispatcher> logger) : IWebhookDispatcher
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task DispatchSyncCompletedAsync(
        Source source,
        SourceRun run,
        CancellationToken cancellationToken = default)
    {
        var endpoints = await db.WebhookEndpoints
            .Where(w => w.IsEnabled)
            .ToListAsync(cancellationToken);

        if (endpoints.Count == 0)
            return;

        var payload = new
        {
            eventType = "sync.completed",
            occurredAt = DateTimeOffset.UtcNow,
            source = new { source.Code, source.Name },
            run = new
            {
                run.Id,
                status = run.Status.ToString(),
                run.ItemsFetched,
                run.ItemsUpserted,
                run.ItemsSkipped,
                run.DurationMs,
                run.Error
            }
        };

        var body = JsonSerializer.Serialize(payload, JsonOptions);
        var bodyBytes = Encoding.UTF8.GetBytes(body);
        var client = httpClientFactory.CreateClient("nirengi-webhooks");

        foreach (var endpoint in endpoints)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var signature = HmacSigner.FormatHeaderValue(HmacSigner.SignHex(endpoint.Secret, bodyBytes));
                using var request = new HttpRequestMessage(HttpMethod.Post, endpoint.Url)
                {
                    Content = new ByteArrayContent(bodyBytes)
                };
                request.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");
                request.Headers.TryAddWithoutValidation(HmacSigner.HeaderName, signature);

                using var response = await client.SendAsync(request, cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    logger.LogWarning(
                        "Webhook başarısız. Url={Url} Status={Status}",
                        endpoint.Url, (int)response.StatusCode);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Webhook gönderilemedi. Url={Url}", endpoint.Url);
            }
        }
    }
}
