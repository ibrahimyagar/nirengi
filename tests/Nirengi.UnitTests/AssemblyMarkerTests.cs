using Nirengi.Core;

namespace Nirengi.UnitTests;

public class AssemblyMarkerTests
{
    [Fact]
    public void Core_AssemblyMarker_TipiYuklenebilir()
    {
        var type = typeof(AssemblyMarker);

        Assert.Equal("Nirengi.Core", type.Namespace);
    }
}
