using Nirengi.Core.Connectors;
using Nirengi.Core.Enums;
using Nirengi.Infrastructure;
using Nirengi.Infrastructure.Connectors;

namespace Nirengi.UnitTests.Connectors;

public class ConnectorResolverTests
{
    [Fact]
    public void Resolve_Ckan_CkanConnectorDoner()
    {
        ISourceConnector[] connectors = [new CkanConnector(new HttpClient())];
        var resolver = new ConnectorResolver(connectors);

        var resolved = resolver.Resolve(SourceType.Ckan);

        Assert.IsType<CkanConnector>(resolved);
    }

    [Fact]
    public void Resolve_KayitliOlmayanTip_Firlatir()
    {
        var resolver = new ConnectorResolver([new CkanConnector(new HttpClient())]);

        Assert.Throws<InvalidOperationException>(() => resolver.Resolve(SourceType.Csv));
    }
}
