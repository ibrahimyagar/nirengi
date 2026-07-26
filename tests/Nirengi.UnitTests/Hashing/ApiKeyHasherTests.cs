using Nirengi.Core.Hashing;

namespace Nirengi.UnitTests.Hashing;

public class ApiKeyHasherTests
{
    [Fact]
    public void Hash_AyniAnahtar_AyniHash()
    {
        var a = ApiKeyHasher.Hash("nirengi-demo-key");
        var b = ApiKeyHasher.Hash("nirengi-demo-key");

        Assert.Equal(a, b);
        Assert.Equal(64, a.Length);
    }

    [Fact]
    public void Hash_Bos_ArgumentException()
    {
        Assert.Throws<ArgumentException>(() => ApiKeyHasher.Hash("  "));
    }

    [Fact]
    public void Prefix_IlkSekizKarakter()
    {
        Assert.Equal("nirengi-", ApiKeyHasher.Prefix("nirengi-demo-key"));
        Assert.Equal("short", ApiKeyHasher.Prefix("short"));
    }
}
