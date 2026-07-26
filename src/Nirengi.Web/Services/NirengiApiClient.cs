using System.Net.Http.Json;
using System.Text.Json;

namespace Nirengi.Web.Services;

public sealed class NirengiApiClient(HttpClient http)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public Task<PagedSources?> GetSourcesAsync(CancellationToken ct = default)
        => http.GetFromJsonAsync<PagedSources>("api/v1/sources", JsonOptions, ct);

    public Task<PagedDatasets?> GetDatasetsAsync(CancellationToken ct = default)
        => http.GetFromJsonAsync<PagedDatasets>("api/v1/datasets", JsonOptions, ct);

    public Task<PagedRecords?> GetRecordsAsync(string? dataset = null, int page = 1, CancellationToken ct = default)
    {
        var url = $"api/v1/records?page={page}&size=20";
        if (!string.IsNullOrWhiteSpace(dataset))
            url += $"&dataset={Uri.EscapeDataString(dataset)}";
        return http.GetFromJsonAsync<PagedRecords>(url, JsonOptions, ct);
    }

    public Task<SourceRunsResponse?> GetRunsAsync(string code, CancellationToken ct = default)
        => http.GetFromJsonAsync<SourceRunsResponse>($"api/v1/sources/{Uri.EscapeDataString(code)}/runs", JsonOptions, ct);

    public Task<PagedApps?> GetAppsAsync(CancellationToken ct = default)
        => http.GetFromJsonAsync<PagedApps>("api/v1/apps", JsonOptions, ct);

    public async Task<SyncResponse?> SyncAsync(string code, CancellationToken ct = default)
    {
        var response = await http.PostAsync($"api/v1/sources/{Uri.EscapeDataString(code)}/sync", null, ct);
        var stream = await response.Content.ReadAsStreamAsync(ct);
        return await JsonSerializer.DeserializeAsync<SyncResponse>(stream, JsonOptions, ct);
    }

    public Task<HealthReady?> GetReadyAsync(CancellationToken ct = default)
        => http.GetFromJsonAsync<HealthReady>("health/ready", JsonOptions, ct);
}

public sealed record PagedSources(List<SourceDto> Items, int Total);
public sealed record SourceDto(Guid Id, string Code, string Name, string Type, string BaseUrl, bool IsEnabled, string? License, string? Attribution);
public sealed record PagedDatasets(List<DatasetDto> Items, int Total);
public sealed record DatasetDto(Guid Id, string Code, string Title, string? Category, string? License, DateTimeOffset UpdatedAt, int RecordCount);
public sealed record PagedRecords(List<RecordDto> Items, int Page, int Size, int Total);
public sealed record RecordDto(Guid Id, string ExternalId, string Title, string? Summary, string? Category, DateTimeOffset? OccurredAt, string DatasetCode, string ContentHash, DateTimeOffset FirstSeenAt, DateTimeOffset LastSeenAt);
public sealed record SourceRunsResponse(string Source, List<RunDto> Items);
public sealed record RunDto(Guid Id, string Status, DateTimeOffset StartedAt, DateTimeOffset? FinishedAt, int ItemsFetched, int ItemsUpserted, int ItemsSkipped, int? DurationMs, string? Error);
public sealed record SyncResponse(string Source, Guid Id, string Status, int ItemsFetched, int ItemsUpserted, int ItemsSkipped, int? DurationMs, string? Error);
public sealed record HealthReady(string Status, bool Database);
public sealed record PagedApps(List<AppDto> Items, int Total);
public sealed record AppDto(Guid Id, string Code, string Name, string Owner, string Url, string? HealthUrl, string HealthStatus, DateTimeOffset? LastCheckedAt, string? LastError);
