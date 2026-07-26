using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Nirengi.Core.Connectors;
using Nirengi.Core.Entities;
using Nirengi.Core.Enums;

namespace Nirengi.Infrastructure.Connectors;

/// <summary>
/// CKAN Action API konnektörü.
/// package_list → package_show; her paket bir Dataset, her resource bir Item olur.
/// </summary>
public sealed class CkanConnector(HttpClient httpClient) : ISourceConnector
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public SourceType Type => SourceType.Ckan;

    public async Task<ConnectorFetchResult> FetchAsync(
        Source source,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (source.Type != SourceType.Ckan)
            throw new InvalidOperationException($"CkanConnector yalnızca {SourceType.Ckan} tipini destekler.");

        var baseUrl = source.BaseUrl.TrimEnd('/');
        var packageIds = await GetPackageListAsync(baseUrl, cancellationToken);

        var datasets = new List<NormalizedDataset>();
        foreach (var packageId in packageIds)
        {
            var package = await GetPackageAsync(baseUrl, packageId, cancellationToken);
            if (package is null)
                continue;

            datasets.Add(MapPackage(package));
        }

        return new ConnectorFetchResult { Datasets = datasets };
    }

    private async Task<IReadOnlyList<string>> GetPackageListAsync(
        string baseUrl,
        CancellationToken cancellationToken)
    {
        var url = $"{baseUrl}/api/3/action/package_list";
        var response = await httpClient.GetFromJsonAsync<CkanEnvelope<List<string>>>(url, JsonOptions, cancellationToken)
            ?? throw new InvalidOperationException("CKAN package_list boş yanıt döndü.");

        if (!response.Success)
            throw new InvalidOperationException($"CKAN package_list başarısız: {response.Error?.Message ?? "bilinmeyen hata"}");

        return response.Result ?? [];
    }

    private async Task<CkanPackage?> GetPackageAsync(
        string baseUrl,
        string packageId,
        CancellationToken cancellationToken)
    {
        var url = $"{baseUrl}/api/3/action/package_show?id={Uri.EscapeDataString(packageId)}";
        var response = await httpClient.GetFromJsonAsync<CkanEnvelope<CkanPackage>>(url, JsonOptions, cancellationToken);

        if (response is null || !response.Success || response.Result is null)
            return null;

        return response.Result;
    }

    private static NormalizedDataset MapPackage(CkanPackage package)
    {
        var code = package.Name ?? package.Id ?? Guid.NewGuid().ToString("N");
        var title = string.IsNullOrWhiteSpace(package.Title) ? code : package.Title!;
        var category = package.Groups?.FirstOrDefault()?.Title
            ?? package.Groups?.FirstOrDefault()?.Name
            ?? package.Tags?.FirstOrDefault()?.Name;
        var license = package.LicenseId is null or "notspecified" ? package.LicenseTitle : package.LicenseId;

        var items = new List<NormalizedItem>();
        if (package.Resources is { Count: > 0 })
        {
            foreach (var resource in package.Resources)
            {
                var externalId = resource.Id ?? $"{code}:{resource.Url}";
                var resourceTitle = string.IsNullOrWhiteSpace(resource.Name) ? externalId : resource.Name!;
                var payload = JsonSerializer.Serialize(new
                {
                    package = code,
                    resource.Id,
                    resource.Name,
                    resource.Format,
                    resource.Url,
                    resource.Description,
                    packageTitle = title,
                    package.Notes,
                    package.MetadataModified
                });

                items.Add(new NormalizedItem
                {
                    ExternalId = externalId,
                    Title = resourceTitle,
                    Summary = resource.Description ?? package.Notes,
                    Category = category,
                    OccurredAt = TryParseDate(package.MetadataModified),
                    PayloadJson = payload
                });
            }
        }
        else
        {
            var payload = JsonSerializer.Serialize(new
            {
                package = code,
                package.Title,
                package.Notes,
                package.MetadataModified,
                package.LicenseId
            });

            items.Add(new NormalizedItem
            {
                ExternalId = code,
                Title = title,
                Summary = package.Notes,
                Category = category,
                OccurredAt = TryParseDate(package.MetadataModified),
                PayloadJson = payload
            });
        }

        return new NormalizedDataset
        {
            Code = code.ToLowerInvariant(),
            Title = title,
            Description = package.Notes,
            Category = category,
            License = license,
            Items = items
        };
    }

    private static DateTimeOffset? TryParseDate(string? value)
        => DateTimeOffset.TryParse(value, out var dt) ? dt : null;

    private sealed class CkanEnvelope<T>
    {
        public bool Success { get; set; }
        public T? Result { get; set; }
        public CkanError? Error { get; set; }
    }

    private sealed class CkanError
    {
        public string? Message { get; set; }
    }

    private sealed class CkanPackage
    {
        public string? Id { get; set; }
        public string? Name { get; set; }
        public string? Title { get; set; }
        public string? Notes { get; set; }
        [JsonPropertyName("license_id")]
        public string? LicenseId { get; set; }
        [JsonPropertyName("license_title")]
        public string? LicenseTitle { get; set; }
        [JsonPropertyName("metadata_modified")]
        public string? MetadataModified { get; set; }
        public List<CkanResource>? Resources { get; set; }
        public List<CkanGroup>? Groups { get; set; }
        public List<CkanTag>? Tags { get; set; }
    }

    private sealed class CkanResource
    {
        public string? Id { get; set; }
        public string? Name { get; set; }
        public string? Format { get; set; }
        public string? Url { get; set; }
        public string? Description { get; set; }
    }

    private sealed class CkanGroup
    {
        public string? Name { get; set; }
        public string? Title { get; set; }
    }

    private sealed class CkanTag
    {
        public string? Name { get; set; }
    }
}
