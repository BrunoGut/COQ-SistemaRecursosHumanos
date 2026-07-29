using Application.Auth;
using Application.Auditoria;
using Application.BancoHoras;
using Application.Common.Contracts;
using Application.LiquidacionesHorasExtras;
using Application.Notificaciones;
using Application.Roles;
using Application.Reportes;
using Application.Sectores;
using Application.SolicitudesHorasExtras;
using Application.SolicitudesUsoHorasCompensatorias;
using Application.Usuarios;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddScoped<IAuditoriaContextAccessor, NullAuditoriaContextAccessor>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUsuarioService, UsuarioService>();
        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<ISectorService, SectorService>();
        services.AddScoped<ISolicitudHoraExtraService, SolicitudHoraExtraService>();
        services.AddScoped<IBancoHorasService, BancoHorasService>();
        services.AddScoped<ISolicitudUsoHorasCompensatoriasService, SolicitudUsoHorasCompensatoriasService>();
        services.AddScoped<ILiquidacionHoraExtraService, LiquidacionHoraExtraService>();
        services.AddScoped<INotificacionService, NotificacionService>();
        services.AddScoped<IAuditoriaService, AuditoriaService>();
        services.AddScoped<IReporteService, ReporteService>();

        return services;
    }
}
