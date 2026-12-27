using Kashkool.Application.Abstractions;
using Kashkool.Infrastructure.Persistence;
using Kashkool.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Kashkool.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Kashkool.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = DatabaseConnection.Resolve(configuration);
        services.AddDbContext<AppDbContext>(options =>
        {
            if (DatabaseConnection.IsPostgres(connectionString)) options.UseNpgsql(connectionString);
            else options.UseSqlite(connectionString);
        });
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        return services;
    }
}
