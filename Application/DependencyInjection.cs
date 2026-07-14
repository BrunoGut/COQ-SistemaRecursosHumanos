using Application.Auth;
using Application.Roles;
using Application.Sectores;
using Application.Usuarios;
using Microsoft.Extensions.DependencyInjection;

namespace Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUsuarioService, UsuarioService>();
        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<ISectorService, SectorService>();

        return services;
    }
}
