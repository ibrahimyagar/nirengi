using Nirengi.Core.Enums;

namespace Nirengi.Core.Entities;

/// <summary>
/// Dış veri kaynağı (ör. Arnavutköy CKAN). Konnektör bu kayda göre çalışır.
/// </summary>
public sealed class Source
{
    public Guid Id { get; private set; }
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public SourceType Type { get; private set; }
    public string BaseUrl { get; private set; } = null!;
    public string? License { get; private set; }
    public string? Attribution { get; private set; }
    public string Cron { get; private set; } = null!;
    public bool IsEnabled { get; private set; }
    public string? ConfigJson { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public ICollection<Dataset> Datasets { get; private set; } = new List<Dataset>();
    public ICollection<SourceRun> Runs { get; private set; } = new List<SourceRun>();

    private Source() { }

    public static Source Create(
        string code,
        string name,
        SourceType type,
        string baseUrl,
        string cron,
        string? license = null,
        string? attribution = null,
        string? configJson = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(baseUrl);
        ArgumentException.ThrowIfNullOrWhiteSpace(cron);

        return new Source
        {
            Id = Guid.NewGuid(),
            Code = code.Trim().ToLowerInvariant(),
            Name = name.Trim(),
            Type = type,
            BaseUrl = baseUrl.Trim().TrimEnd('/'),
            Cron = cron.Trim(),
            License = license?.Trim(),
            Attribution = attribution?.Trim(),
            ConfigJson = configJson,
            IsEnabled = true,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    public void Disable() => IsEnabled = false;
    public void Enable() => IsEnabled = true;
}
