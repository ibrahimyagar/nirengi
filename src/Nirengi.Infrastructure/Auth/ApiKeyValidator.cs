using Microsoft.EntityFrameworkCore;
using Nirengi.Core.Auth;
using Nirengi.Core.Hashing;
using Nirengi.Infrastructure.Persistence;

namespace Nirengi.Infrastructure.Auth;

public sealed class ApiKeyValidator(NirengiDbContext db) : IApiKeyValidator
{
    public async Task<bool> ValidateAsync(string rawKey, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rawKey))
            return false;

        var hash = ApiKeyHasher.Hash(rawKey);
        var key = await db.ApiKeys
            .FirstOrDefaultAsync(k => k.KeyHash == hash && k.IsActive, cancellationToken);

        if (key is null)
            return false;

        key.MarkUsed();
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
