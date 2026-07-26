using Nirengi.Core.Enums;

namespace Nirengi.Core.Entities;

/// <summary>
/// MyApps tarzı katalog uygulaması. HealthUrl varsa periyodik / on-demand kontrol edilir.
/// </summary>
public sealed class CatalogApp
{
    public Guid Id { get; private set; }
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string Owner { get; private set; } = null!;
    public string Url { get; private set; } = null!;
    public string? HealthUrl { get; private set; }
    public AppHealthStatus HealthStatus { get; private set; }
    public DateTimeOffset? LastCheckedAt { get; private set; }
    public string? LastError { get; private set; }
    public int SortOrder { get; private set; }
    public bool IsEnabled { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private CatalogApp() { }

    public static CatalogApp Create(
        string code,
        string name,
        string owner,
        string url,
        string? healthUrl = null,
        int sortOrder = 0)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(owner);
        ArgumentException.ThrowIfNullOrWhiteSpace(url);

        return new CatalogApp
        {
            Id = Guid.NewGuid(),
            Code = code.Trim().ToLowerInvariant(),
            Name = name.Trim(),
            Owner = owner.Trim(),
            Url = url.Trim(),
            HealthUrl = string.IsNullOrWhiteSpace(healthUrl) ? null : healthUrl.Trim(),
            HealthStatus = AppHealthStatus.Unknown,
            SortOrder = sortOrder,
            IsEnabled = true,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    public void RecordHealth(AppHealthStatus status, string? error = null, DateTimeOffset? at = null)
    {
        HealthStatus = status;
        LastCheckedAt = at ?? DateTimeOffset.UtcNow;
        LastError = error;
    }

    public void Disable() => IsEnabled = false;
    public void Enable() => IsEnabled = true;
}
