namespace Nirengi.Core.Hashing;

/// <summary>
/// API anahtarını saklamadan önce hash'ler. Ham anahtar DB'ye yazılmaz.
/// ContentHasher ile aynı SHA-256 hex formatı — tek parmak izi stili.
/// </summary>
public static class ApiKeyHasher
{
    public const int PrefixLength = 8;

    public static string Hash(string rawKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rawKey);
        return ContentHasher.Compute(rawKey.Trim());
    }

    /// <summary>
    /// Liste/UI için kısa önek (ilk 8 karakter). Eşleştirme hash ile yapılır.
    /// </summary>
    public static string Prefix(string rawKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rawKey);
        var trimmed = rawKey.Trim();
        return trimmed.Length <= PrefixLength
            ? trimmed
            : trimmed[..PrefixLength];
    }
}
