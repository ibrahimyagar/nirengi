using Microsoft.AspNetCore.Http;
using Nirengi.Infrastructure.Auth;

namespace Nirengi.UnitTests.Auth;

public class RequireApiKeyFilterTests
{
    [Fact]
    public void TryExtractRawKey_XApiKey_Header()
    {
        var ctx = new DefaultHttpContext();
        ctx.Request.Headers[RequireApiKeyFilter.HeaderName] = "nirengi-demo-key";

        Assert.True(RequireApiKeyFilter.TryExtractRawKey(ctx.Request, out var key));
        Assert.Equal("nirengi-demo-key", key);
    }

    [Fact]
    public void TryExtractRawKey_Bearer_Authorization()
    {
        var ctx = new DefaultHttpContext();
        ctx.Request.Headers.Authorization = "Bearer token-123";

        Assert.True(RequireApiKeyFilter.TryExtractRawKey(ctx.Request, out var key));
        Assert.Equal("token-123", key);
    }

    [Fact]
    public void TryExtractRawKey_Yoksa_False()
    {
        var ctx = new DefaultHttpContext();
        Assert.False(RequireApiKeyFilter.TryExtractRawKey(ctx.Request, out _));
    }

    [Fact]
    public void TryExtractRawKey_XApiKey_BearerUzerindeOncelikli()
    {
        var ctx = new DefaultHttpContext();
        ctx.Request.Headers[RequireApiKeyFilter.HeaderName] = "from-header";
        ctx.Request.Headers.Authorization = "Bearer from-bearer";

        Assert.True(RequireApiKeyFilter.TryExtractRawKey(ctx.Request, out var key));
        Assert.Equal("from-header", key);
    }
}
