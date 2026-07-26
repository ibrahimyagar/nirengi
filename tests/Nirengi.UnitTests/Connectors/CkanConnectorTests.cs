using Nirengi.Core.Entities;
using Nirengi.Core.Enums;
using Nirengi.Infrastructure.Connectors;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace Nirengi.UnitTests.Connectors;

public class CkanConnectorTests : IDisposable
{
    private readonly WireMockServer _server;
    private readonly HttpClient _httpClient;

    public CkanConnectorTests()
    {
        _server = WireMockServer.Start();
        _httpClient = new HttpClient { BaseAddress = new Uri(_server.Urls[0]) };
    }

    public void Dispose()
    {
        _httpClient.Dispose();
        _server.Stop();
        _server.Dispose();
    }

    [Fact]
    public async Task FetchAsync_IkiPaket_DatasetVeResourceItemUretir()
    {
        _server
            .Given(Request.Create().WithPath("/api/3/action/package_list").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""
                {
                  "success": true,
                  "result": ["kultur-sanat", "tuik-egitim-istatistikleri"]
                }
                """));

        StubPackageShow("kultur-sanat", """
            {
              "success": true,
              "result": {
                "id": "pkg-1",
                "name": "kultur-sanat",
                "title": "Tuik Kultur Sanat",
                "notes": "Kultur verileri",
                "license_id": "cc-by",
                "metadata_modified": "2024-05-22T08:39:00Z",
                "tags": [{ "name": "kultur" }],
                "resources": [
                  {
                    "id": "res-1",
                    "name": "tuik_kultur_sanat.xlsx",
                    "format": "XLSX",
                    "url": "https://example.com/kultur.xlsx",
                    "description": "Excel dosyasi"
                  }
                ]
              }
            }
            """);

        StubPackageShow("tuik-egitim-istatistikleri", """
            {
              "success": true,
              "result": {
                "id": "pkg-2",
                "name": "tuik-egitim-istatistikleri",
                "title": "Tuik Egitim",
                "notes": null,
                "license_id": "notspecified",
                "metadata_modified": "2024-01-01T00:00:00Z",
                "resources": []
              }
            }
            """);

        var connector = new CkanConnector(_httpClient);
        var source = Source.Create(
            code: "arnavutkoy-ckan",
            name: "Test CKAN",
            type: SourceType.Ckan,
            baseUrl: _server.Urls[0],
            cron: "0 * * * *");

        var result = await connector.FetchAsync(source);

        Assert.Equal(2, result.Datasets.Count);

        var kultur = result.Datasets.Single(d => d.Code == "kultur-sanat");
        Assert.Equal("Tuik Kultur Sanat", kultur.Title);
        Assert.Equal("cc-by", kultur.License);
        Assert.Single(kultur.Items);
        Assert.Equal("res-1", kultur.Items[0].ExternalId);
        Assert.Contains("kultur.xlsx", kultur.Items[0].PayloadJson);

        var egitim = result.Datasets.Single(d => d.Code == "tuik-egitim-istatistikleri");
        Assert.Single(egitim.Items);
        Assert.Equal("tuik-egitim-istatistikleri", egitim.Items[0].ExternalId);
    }

    [Fact]
    public async Task FetchAsync_PackageListBasarisiz_ExceptionFirlatir()
    {
        _server
            .Given(Request.Create().WithPath("/api/3/action/package_list").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody("""{ "success": false, "error": { "message": "auth failed" } }"""));

        var connector = new CkanConnector(_httpClient);
        var source = Source.Create(
            "ckan", "CKAN", SourceType.Ckan, _server.Urls[0], "0 * * * *");

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => connector.FetchAsync(source));
        Assert.Contains("package_list", ex.Message);
    }

    [Fact]
    public async Task FetchAsync_YanlisSourceType_ExceptionFirlatir()
    {
        var connector = new CkanConnector(_httpClient);
        var source = Source.Create(
            "rest", "REST", SourceType.Rest, _server.Urls[0], "0 * * * *");

        await Assert.ThrowsAsync<InvalidOperationException>(() => connector.FetchAsync(source));
    }

    private void StubPackageShow(string id, string body)
    {
        _server
            .Given(Request.Create()
                .WithPath("/api/3/action/package_show")
                .WithParam("id", id)
                .UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody(body));
    }
}
