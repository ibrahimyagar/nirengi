namespace Nirengi.Core.Connectors;

/// <summary>
/// Konnektörün ürettiği kanonik paket. Ingest katmanı bunu DB'ye yazar.
/// </summary>
public sealed class ConnectorFetchResult
{
    public required IReadOnlyList<NormalizedDataset> Datasets { get; init; }
}

public sealed class NormalizedDataset
{
    public required string Code { get; init; }
    public required string Title { get; init; }
    public string? Description { get; init; }
    public string? Category { get; init; }
    public string? License { get; init; }
    public required IReadOnlyList<NormalizedItem> Items { get; init; }
}

/// <summary>
/// Tek kayıt adayı. ContentHash ingest sırasında PayloadJson üzerinden hesaplanır.
/// </summary>
public sealed class NormalizedItem
{
    public required string ExternalId { get; init; }
    public required string Title { get; init; }
    public string? Summary { get; init; }
    public string? Category { get; init; }
    public DateTimeOffset? OccurredAt { get; init; }
    public string? NeighborhoodCode { get; init; }
    public double? Latitude { get; init; }
    public double? Longitude { get; init; }
    public required string PayloadJson { get; init; }
}
