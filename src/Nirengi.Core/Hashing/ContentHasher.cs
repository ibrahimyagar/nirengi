using System.Security.Cryptography;
using System.Text;

namespace Nirengi.Core.Hashing;

/// <summary>
/// İçerik parmak izi. Aynı payload → aynı hash → gereksiz DB yazımı yok.
/// SHA-256 seçildi: çakışma riski pratikte yok, .NET'te yerleşik, ek paket yok.
/// </summary>
public static class ContentHasher
{
    public static string Compute(string content)
    {
        ArgumentNullException.ThrowIfNull(content);

        var bytes = Encoding.UTF8.GetBytes(content);
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    /// <summary>
    /// Birden fazla alanı tek string'de birleştirip hash'ler.
    /// Sıra sabit olmalı; yoksa aynı veri farklı hash üretir.
    /// </summary>
    public static string ComputeFromParts(params string?[] parts)
    {
        var normalized = string.Join('\u001f', parts.Select(p => p?.Trim() ?? string.Empty));
        return Compute(normalized);
    }
}
