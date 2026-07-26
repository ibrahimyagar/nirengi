namespace Nirengi.Core.Entities;

/// <summary>
/// Sync tamamlanınca HMAC imzalı POST alan abone URL'si.
/// Secret outbound imza için gerekli; demo'da düz metin (üretimde şifreli tutulabilir).
/// </summary>
public sealed class WebhookEndpoint
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = null!;
    public string Url { get; private set; } = null!;
    public string Secret { get; private set; } = null!;
    public bool IsEnabled { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private WebhookEndpoint() { }

    public static WebhookEndpoint Create(string name, string url, string secret)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(url);
        ArgumentException.ThrowIfNullOrWhiteSpace(secret);

        if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException("Webhook URL http(s) olmalı.", nameof(url));
        }

        return new WebhookEndpoint
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            Url = uri.AbsoluteUri,
            Secret = secret.Trim(),
            IsEnabled = true,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    public void Disable() => IsEnabled = false;
    public void Enable() => IsEnabled = true;
}
