using Nirengi.Core.Entities;
using Nirengi.Core.Enums;

namespace Nirengi.UnitTests.Entities;

public class SourceTests
{
    [Fact]
    public void Create_Code_LowercaseTrimOlur()
    {
        var source = Source.Create(
            code: "  Arnavutkoy-Ckan  ",
            name: "Arnavutköy Açık Veri",
            type: SourceType.Ckan,
            baseUrl: "https://acikveri.ankageo.com/",
            cron: "0 * * * *",
            license: "CC BY 4.0");

        Assert.Equal("arnavutkoy-ckan", source.Code);
        Assert.Equal("https://acikveri.ankageo.com", source.BaseUrl);
        Assert.True(source.IsEnabled);
    }

    [Fact]
    public void SourceRun_Complete_SureyiYazar()
    {
        var run = SourceRun.Start(Guid.NewGuid());
        run.Complete(fetched: 10, upserted: 8, skipped: 2);

        Assert.Equal(SourceRunStatus.Succeeded, run.Status);
        Assert.Equal(10, run.ItemsFetched);
        Assert.Equal(8, run.ItemsUpserted);
        Assert.Equal(2, run.ItemsSkipped);
        Assert.NotNull(run.FinishedAt);
        Assert.True(run.DurationMs >= 0);
    }
}
