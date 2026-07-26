using Nirengi.Core.Hashing;

namespace Nirengi.UnitTests.Hashing;

public class ContentHasherTests
{
    [Fact]
    public void Compute_AyniIcerik_AyniHashUretir()
    {
        var a = ContentHasher.Compute("""{"name":"Hadimkoy"}""");
        var b = ContentHasher.Compute("""{"name":"Hadimkoy"}""");

        Assert.Equal(a, b);
        Assert.Equal(64, a.Length); // SHA-256 hex
    }

    [Fact]
    public void Compute_FarkliIcerik_FarkliHashUretir()
    {
        var a = ContentHasher.Compute("""{"name":"Hadimkoy"}""");
        var b = ContentHasher.Compute("""{"name":"Tayakadin"}""");

        Assert.NotEqual(a, b);
    }

    [Fact]
    public void ComputeFromParts_SirayiKorur()
    {
        var ordered = ContentHasher.ComputeFromParts("a", "b");
        var swapped = ContentHasher.ComputeFromParts("b", "a");

        Assert.NotEqual(ordered, swapped);
    }

    [Fact]
    public void Compute_Null_ArgumentNullExceptionFirlatir()
    {
        Assert.Throws<ArgumentNullException>(() => ContentHasher.Compute(null!));
    }
}
