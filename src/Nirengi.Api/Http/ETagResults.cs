using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Nirengi.Api.Http;

public static class ETagResults
{
    public static IResult OkWithETag<T>(HttpContext http, T payload)
    {
        var json = JsonSerializer.Serialize(payload);
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json)));
        var etag = $"\"{hash}\"";

        if (http.Request.Headers.IfNoneMatch.Contains(etag))
            return Results.StatusCode(StatusCodes.Status304NotModified);

        http.Response.Headers.ETag = etag;
        http.Response.Headers.CacheControl = "private, max-age=30";
        return Results.Ok(payload);
    }
}
