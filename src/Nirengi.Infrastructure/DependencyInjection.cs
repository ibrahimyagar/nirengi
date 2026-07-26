using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nirengi.Infrastructure.Persistence;

namespace Nirengi.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Nirengi")
            ?? throw new InvalidOperationException("Connection string 'Nirengi' bulunamadı.");

        services.AddDbContext<NirengiDbContext>(options =>
            options.UseNpgsql(connectionString));

        return services;
    }
}
