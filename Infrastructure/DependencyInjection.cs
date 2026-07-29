using Application.Common.Contracts;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Commands;
using Infrastructure.Persistence.Queries;
using Infrastructure.Security;
using Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration, string? webRootPath = null)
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
        services.AddScoped<IRolCommands, RolCommands>();
        services.AddScoped<ISectorQueries, SectorQueries>();
        services.AddScoped<ISectorCommands, SectorCommands>();
        services.AddScoped<ISolicitudHoraExtraQueries, SolicitudHoraExtraQueries>();
        services.AddScoped<ISolicitudHoraExtraCommands, SolicitudHoraExtraCommands>();
        services.AddScoped<IBancoHorasQueries, BancoHorasQueries>();
        services.AddScoped<IBancoHorasCommands, BancoHorasCommands>();
        services.AddScoped<ISolicitudUsoHorasCompensatoriasQueries, SolicitudUsoHorasCompensatoriasQueries>();
        services.AddScoped<ISolicitudUsoHorasCompensatoriasCommands, SolicitudUsoHorasCompensatoriasCommands>();
        services.AddScoped<ILiquidacionHoraExtraQueries, LiquidacionHoraExtraQueries>();
        services.AddScoped<ILiquidacionHoraExtraCommands, LiquidacionHoraExtraCommands>();
        services.AddScoped<INotificacionQueries, NotificacionQueries>();
        services.AddScoped<INotificacionCommands, NotificacionCommands>();
        services.AddScoped<IAuditoriaQueries, AuditoriaQueries>();
        services.AddScoped<IAuditoriaCommands, AuditoriaCommands>();
        services.AddScoped<IReporteQueries, ReporteQueries>();
        services.AddScoped<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddScoped<ITokenService, SignedTokenService>();
        services.AddSingleton<IUsuarioImagenPerfilStorage>(
            new FileSystemUsuarioImagenPerfilStorage(webRootPath ?? Path.Combine(AppContext.BaseDirectory, "wwwroot")));

        return services;
    }
}
