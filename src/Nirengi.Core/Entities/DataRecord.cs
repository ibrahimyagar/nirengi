namespace Nirengi.Core.Entities;

/// <summary>
/// Normalize edilmiş tek kayıt.
/// "Record" yerine DataRecord: xUnit'te de Record tipi var, isim çakışmasını önler.
/// payloadJson = kaynağın ham hali (şema değişse kaybolmaz).
/// ContentHash = idempotent upsert anahtarı.
/// </summary>
public sealed class DataRecord
{
    public Guid Id { get; private set; }
    public Guid DatasetId { get; private set; }
    public string ExternalId { get; private set; } = null!;
    public string Title { get; private set; } = null!;
    public string? Summary { get; private set; }
    public string? Category { get; private set; }
    public DateTimeOffset? OccurredAt { get; private set; }
    public Guid? NeighborhoodId { get; private set; }
    public double? Latitude { get; private set; }
    public double? Longitude { get; private set; }
    public string PayloadJson { get; private set; } = null!;
    public string ContentHash { get; private set; } = null!;
    public DateTimeOffset FirstSeenAt { get; private set; }
    public DateTimeOffset LastSeenAt { get; private set; }

    public Dataset Dataset { get; private set; } = null!;
    public Neighborhood? Neighborhood { get; private set; }

    private DataRecord() { }

    public static DataRecord Create(
        Guid datasetId,
        string externalId,
        string title,
        string payloadJson,
        string contentHash,
        string? summary = null,
        string? category = null,
        DateTimeOffset? occurredAt = null,
        Guid? neighborhoodId = null,
        double? latitude = null,
        double? longitude = null)
    {
        if (datasetId == Guid.Empty)
            throw new ArgumentException("DatasetId boş olamaz.", nameof(datasetId));
        ArgumentException.ThrowIfNullOrWhiteSpace(externalId);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(payloadJson);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentHash);

        var now = DateTimeOffset.UtcNow;
        return new DataRecord
        {
            Id = Guid.NewGuid(),
            DatasetId = datasetId,
            ExternalId = externalId.Trim(),
            Title = title.Trim(),
            Summary = summary?.Trim(),
            Category = category?.Trim(),
            OccurredAt = occurredAt,
            NeighborhoodId = neighborhoodId,
            Latitude = latitude,
            Longitude = longitude,
            PayloadJson = payloadJson,
            ContentHash = contentHash,
            FirstSeenAt = now,
            LastSeenAt = now
        };
    }

    /// <summary>
    /// Aynı externalId tekrar geldiğinde:
    /// - hash aynıysa sadece LastSeenAt güncellenir (skip) → false
    /// - hash farklıysa içerik güncellenir (upsert) → true
    /// </summary>
    public bool ApplyIncoming(
        string title,
        string payloadJson,
        string contentHash,
        string? summary,
        string? category,
        DateTimeOffset? occurredAt,
        Guid? neighborhoodId,
        double? latitude,
        double? longitude)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(payloadJson);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentHash);

        LastSeenAt = DateTimeOffset.UtcNow;

        if (ContentHash == contentHash)
            return false;

        Title = title.Trim();
        Summary = summary?.Trim();
        Category = category?.Trim();
        OccurredAt = occurredAt;
        NeighborhoodId = neighborhoodId;
        Latitude = latitude;
        Longitude = longitude;
        PayloadJson = payloadJson;
        ContentHash = contentHash;
        return true;
    }
}
