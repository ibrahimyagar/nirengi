using Nirengi.Core.Hashing;

namespace Nirengi.Core.Entities;

/// <summary>
/// Mutating / admin endpoint'ler için API anahtarı. Yalnızca hash saklanır.
/// </summary>
public sealed class ApiKey
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = null!;
    public string KeyPrefix { get; private set; } = null!;
    public string KeyHash { get; private set; } = null!;
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? LastUsedAt { get; private set; }

    private ApiKey() { }

    public static ApiKey Create(string name, string rawKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(rawKey);

        return new ApiKey
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            KeyPrefix = ApiKeyHasher.Prefix(rawKey),
            KeyHash = ApiKeyHasher.Hash(rawKey),
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    public void MarkUsed(DateTimeOffset? at = null) => LastUsedAt = at ?? DateTimeOffset.UtcNow;

    public void Deactivate() => IsActive = false;

    public void Activate() => IsActive = true;
}
