using Application.Common.Contracts;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Commands;
using Infrastructure.Persistence.Queries;
using Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<AuthTokenOptions>(options =>
        {
            var section = configuration.GetSection("AuthToken");
            options.Issuer = section["Issuer"] ?? options.Issuer;
            options.Secret = section["Secret"] ?? options.Secret;

            if (int.TryParse(section["ExpirationMinutes"], out var expirationMinutes))
            {
                options.ExpirationMinutes = expirationMinutes;
            }
        });

        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Server=localhost\\SQLEXPRESS;Database=RecursosHumanos;Trusted_Connection=True;TrustServerCertificate=True;";

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddScoped<IUsuarioQueries, UsuarioQueries>();
        services.AddScoped<IUsuarioCommands, UsuarioCommands>();
        services.AddScoped<IRolQueries, RolQueries>();
        services.AddScoped<ISectorQueries, SectorQueries>();
        services.AddScoped<ISectorCommands, SectorCommands>();
        services.AddScoped<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddScoped<ITokenService, SignedTokenService>();

        return services;
    }
}
