namespace Nirengi.Core.Auth;

public interface IApiKeyValidator
{
    /// <summary>
    /// Ham anahtarı hash'leyip aktif kayıtla eşleştirir; geçerliyse LastUsedAt günceller.
    /// </summary>
    Task<bool> ValidateAsync(string rawKey, CancellationToken cancellationToken = default);
}
