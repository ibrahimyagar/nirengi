using System.Security.Cryptography;
using System.Text;

namespace Nirengi.Core.Hashing;

/// <summary>
/// Outbound webhook imzası. Alıcı aynı secret ile gövdeyi doğrular.
/// Header değeri: <c>sha256=&lt;hex&gt;</c> (GitHub tarzı).
/// </summary>
public static class HmacSigner
{
    public const string HeaderName = "X-Nirengi-Signature";

    public static string SignHex(string secret, ReadOnlySpan<byte> body)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(secret);

        var key = Encoding.UTF8.GetBytes(secret);
        var hash = HMACSHA256.HashData(key, body);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    public static string SignHex(string secret, string body)
    {
        ArgumentNullException.ThrowIfNull(body);
        return SignHex(secret, Encoding.UTF8.GetBytes(body));
    }

    public static string FormatHeaderValue(string hexDigest)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hexDigest);
        return $"sha256={hexDigest.Trim().ToLowerInvariant()}";
    }

    public static bool Verify(string secret, string body, string? headerValue)
    {
        if (string.IsNullOrWhiteSpace(headerValue))
            return false;

        var expected = FormatHeaderValue(SignHex(secret, body));
        var expectedBytes = Encoding.UTF8.GetBytes(expected);
        var actualBytes = Encoding.UTF8.GetBytes(headerValue.Trim());
        if (expectedBytes.Length != actualBytes.Length)
            return false;

        return CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes);
    }
}
