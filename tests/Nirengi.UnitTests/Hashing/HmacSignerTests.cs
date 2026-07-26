using Nirengi.Core.Hashing;

namespace Nirengi.UnitTests.Hashing;

public class HmacSignerTests
{
    [Fact]
    public void SignHex_AyniGirdi_AyniImza()
    {
        var body = """{"eventType":"sync.completed"}""";
        var a = HmacSigner.SignHex("secret", body);
        var b = HmacSigner.SignHex("secret", body);

        Assert.Equal(a, b);
        Assert.Equal(64, a.Length);
    }

    [Fact]
    public void FormatHeaderValue_Sha256Prefix()
    {
        var hex = HmacSigner.SignHex("s", "body");
        Assert.Equal($"sha256={hex}", HmacSigner.FormatHeaderValue(hex));
    }

    [Fact]
    public void Verify_GecerliImza_True()
    {
        const string secret = "whsec_demo";
        const string body = """{"ok":true}""";
        var header = HmacSigner.FormatHeaderValue(HmacSigner.SignHex(secret, body));

        Assert.True(HmacSigner.Verify(secret, body, header));
    }

    [Fact]
    public void Verify_YanlisImza_False()
    {
        Assert.False(HmacSigner.Verify("secret", "body", "sha256=deadbeef"));
        Assert.False(HmacSigner.Verify("secret", "body", null));
    }
}
