using System.Net.Http.Headers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Nirengi.Core.Auth;

namespace Nirengi.Infrastructure.Auth;

/// <summary>
/// Mutating/admin endpoint'ler için API anahtarı zorunluluğu.
/// Kabul: <c>X-Api-Key</c> veya <c>Authorization: Bearer</c>.
/// </summary>
public sealed class RequireApiKeyFilter : IEndpointFilter
{
    public const string HeaderName = "X-Api-Key";

    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        if (!TryExtractRawKey(context.HttpContext.Request, out var rawKey))
        {
            return Results.Problem(
                title: "API anahtarı gerekli",
                detail: $"'{HeaderName}' veya 'Authorization: Bearer' gönderin.",
                statusCode: StatusCodes.Status401Unauthorized);
        }

        var validator = context.HttpContext.RequestServices.GetRequiredService<IApiKeyValidator>();
        if (!await validator.ValidateAsync(rawKey, context.HttpContext.RequestAborted))
        {
            return Results.Problem(
                title: "Geçersiz API anahtarı",
                detail: "Anahtar bulunamadı veya pasif.",
                statusCode: StatusCodes.Status401Unauthorized);
        }

        return await next(context);
    }

    public static bool TryExtractRawKey(HttpRequest request, out string rawKey)
    {
        if (request.Headers.TryGetValue(HeaderName, out var headerValues))
        {
            var fromHeader = headerValues.FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(fromHeader))
            {
                rawKey = fromHeader.Trim();
                return true;
            }
        }

        var auth = request.Headers.Authorization.FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(auth)
            && AuthenticationHeaderValue.TryParse(auth, out var parsed)
            && string.Equals(parsed.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase)
            && !string.IsNullOrWhiteSpace(parsed.Parameter))
        {
            rawKey = parsed.Parameter.Trim();
            return true;
        }

        rawKey = string.Empty;
        return false;
    }
}

public static class RequireApiKeyEndpointExtensions
{
    public static RouteHandlerBuilder RequireApiKey(this RouteHandlerBuilder builder)
        => builder.AddEndpointFilter<RequireApiKeyFilter>();

    public static RouteGroupBuilder RequireApiKey(this RouteGroupBuilder builder)
        => builder.AddEndpointFilter<RequireApiKeyFilter>();
}
