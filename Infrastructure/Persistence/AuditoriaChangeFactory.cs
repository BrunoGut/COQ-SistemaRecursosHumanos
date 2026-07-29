using System.Text.Json;
using Application.Common.Contracts;
using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Infrastructure.Persistence;

internal static class AuditoriaChangeFactory
{
    private static readonly JsonSerializerOptions JsonOptions = new();

    public static IReadOnlyCollection<PendingAuditoria> Create(
        ChangeTracker changeTracker,
        IAuditoriaContextAccessor? context)
    {
        changeTracker.DetectChanges();

        return changeTracker.Entries()
            .Where(entry => entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Select(entry => CreateEntry(entry, context))
            .Where(entry => entry is not null)
            .Cast<PendingAuditoria>()
            .ToList();
    }

    private static PendingAuditoria? CreateEntry(
        EntityEntry entry,
        IAuditoriaContextAccessor? context)
    {
        var action = GetAction(entry);
        if (action is null)
        {
            return null;
        }

        var previousValues = new Dictionary<string, object?>();
        var newValues = new Dictionary<string, object?>();

        foreach (var property in entry.Properties.Where(ShouldIncludeProperty))
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    newValues[property.Metadata.Name] = NormalizeValue(property.CurrentValue);
                    break;
                case EntityState.Deleted:
                    previousValues[property.Metadata.Name] = NormalizeValue(property.OriginalValue);
                    break;
                case EntityState.Modified when property.IsModified:
                    previousValues[property.Metadata.Name] = NormalizeValue(property.OriginalValue);
                    newValues[property.Metadata.Name] = NormalizeValue(property.CurrentValue);
                    break;
            }
        }

        if (entry.State == EntityState.Modified &&
            newValues.Count == 0 &&
            !(entry.Entity is Usuario &&
              IsChanged(entry, nameof(Usuario.PasswordHash))))
        {
            return null;
        }

        return new PendingAuditoria(
            entry,
            context?.UsuarioId ?? GetFallbackUserId(entry),
            action,
            entry.Metadata.ClrType.Name,
            Serialize(previousValues),
            Serialize(newValues),
            context?.DireccionIp,
            context?.UserAgent);
    }

    private static string? GetAction(EntityEntry entry)
    {
        return entry.Entity switch
        {
            Auditoria => null,
            HistorialSolicitudHoraExtra => null,
            HistorialSolicitudUsoHorasCompensatorias => null,
            SolicitudUsoHorasCompensatorias => null,
            Usuario usuario => GetUsuarioAction(entry, usuario),
            Rol rol => GetRolAction(entry, rol),
            UsuarioRol usuarioRol => GetUsuarioRolAction(entry, usuarioRol),
            Sector sector => GetSectorAction(entry, sector),
            UsuarioJefe usuarioJefe => GetUsuarioJefeAction(entry, usuarioJefe),
            SolicitudHoraExtra solicitud => GetSolicitudHoraExtraAction(entry, solicitud),
            MovimientoBancoHoras movimiento => GetMovimientoBancoHorasAction(entry, movimiento),
            LiquidacionHoraExtra liquidacion => GetLiquidacionAction(entry, liquidacion),
            Notificacion notificacion => GetNotificacionAction(entry, notificacion),
            _ => null
        };
    }

    private static string GetUsuarioAction(EntityEntry entry, Usuario usuario)
    {
        if (entry.State == EntityState.Added)
        {
            return "Crear usuario";
        }

        if (entry.State == EntityState.Deleted)
        {
            return "Eliminar usuario";
        }

        if (IsChanged(entry, nameof(Usuario.Activo)))
        {
            return usuario.Activo ? "Activar usuario" : "Desactivar usuario";
        }

        if (IsChanged(entry, nameof(Usuario.SectorId)))
        {
            return "Cambiar sector de usuario";
        }

        if (IsChanged(entry, nameof(Usuario.PasswordHash)))
        {
            return "Cambiar contrasena de usuario";
        }

        if (IsChanged(entry, nameof(Usuario.ImagenPerfilUrl)))
        {
            return "Actualizar imagen de usuario";
        }

        return "Modificar usuario";
    }

    private static string GetRolAction(EntityEntry entry, Rol rol)
    {
        if (entry.State == EntityState.Added)
        {
            return "Crear rol";
        }

        if (entry.State == EntityState.Deleted)
        {
            return "Eliminar rol";
        }

        return IsChanged(entry, nameof(Rol.Activo))
            ? rol.Activo ? "Activar rol" : "Desactivar rol"
            : "Modificar rol";
    }

    private static string GetUsuarioRolAction(EntityEntry entry, UsuarioRol usuarioRol)
    {
        if (entry.State == EntityState.Deleted)
        {
            return "Quitar rol de usuario";
        }

        return usuarioRol.Activo
            ? "Asignar rol a usuario"
            : "Quitar rol de usuario";
    }

    private static string GetSectorAction(EntityEntry entry, Sector sector)
    {
        if (entry.State == EntityState.Added)
        {
            return "Crear sector";
        }

        if (entry.State == EntityState.Deleted)
        {
            return "Eliminar sector";
        }

        return IsChanged(entry, nameof(Sector.Activo))
            ? sector.Activo ? "Activar sector" : "Desactivar sector"
            : "Modificar sector";
    }

    private static string GetUsuarioJefeAction(EntityEntry entry, UsuarioJefe usuarioJefe)
    {
        if (entry.State == EntityState.Deleted)
        {
            return "Quitar jefe de usuario";
        }

        return usuarioJefe.Activo
            ? "Asignar jefe a usuario"
            : "Quitar jefe de usuario";
    }

    private static string GetSolicitudHoraExtraAction(
        EntityEntry entry,
        SolicitudHoraExtra solicitud)
    {
        if (entry.State == EntityState.Added)
        {
            return "Crear solicitud de horas extra";
        }

        if (entry.State == EntityState.Deleted)
        {
            return "Eliminar solicitud de horas extra";
        }

        if (IsChanged(entry, nameof(SolicitudHoraExtra.EstadoAprobacionJefeSector)))
        {
            return solicitud.EstadoAprobacionJefeSector == EstadoAprobacionJefeSector.Aprobada
                ? "Aprobar solicitud por jefe"
                : "Rechazar solicitud por jefe";
        }

        if (IsChanged(entry, nameof(SolicitudHoraExtra.EstadoAprobacionRrhh)))
        {
            return solicitud.EstadoAprobacionRrhh == EstadoAprobacionRrhh.Aprobada
                ? "Aprobar solicitud por RRHH"
                : "Rechazar solicitud por RRHH";
        }

        if (IsChanged(entry, nameof(SolicitudHoraExtra.Estado)))
        {
            return solicitud.Estado switch
            {
                EstadoSolicitudHoraExtra.Cancelada => "Cancelar solicitud de horas extra",
                EstadoSolicitudHoraExtra.Cumplida => "Marcar solicitud como cumplida",
                EstadoSolicitudHoraExtra.Aprobada => "Aprobar solicitud de horas extra",
                EstadoSolicitudHoraExtra.Rechazada => "Rechazar solicitud de horas extra",
                _ => "Cambiar estado de solicitud"
            };
        }

        return IsChanged(entry, nameof(SolicitudHoraExtra.CantidadMinutosReal)) ||
               IsChanged(entry, nameof(SolicitudHoraExtra.HoraEntradaReal)) ||
               IsChanged(entry, nameof(SolicitudHoraExtra.HoraSalidaReal))
            ? "Modificar horas reales de solicitud"
            : "Modificar solicitud de horas extra";
    }

    private static string? GetMovimientoBancoHorasAction(
        EntityEntry entry,
        MovimientoBancoHoras movimiento)
    {
        if (entry.State == EntityState.Added)
        {
            if (movimiento.SolicitudUsoHorasCompensatoriasId.HasValue)
            {
                return null;
            }

            return movimiento.TipoMovimiento switch
            {
                TipoMovimientoBancoHoras.AjustePositivo => "Registrar ajuste manual positivo",
                TipoMovimientoBancoHoras.AjusteNegativo => "Registrar ajuste manual negativo",
                TipoMovimientoBancoHoras.Credito => "Crear credito de banco de horas",
                TipoMovimientoBancoHoras.Debito => "Crear debito de banco de horas",
                TipoMovimientoBancoHoras.Reversion => "Crear reversion de banco de horas",
                _ => "Crear movimiento de banco de horas"
            };
        }

        if (entry.State == EntityState.Deleted)
        {
            return "Eliminar movimiento de banco de horas";
        }

        return IsChanged(entry, nameof(MovimientoBancoHoras.Anulado)) && movimiento.Anulado
            ? "Anular movimiento de banco de horas"
            : "Modificar movimiento de banco de horas";
    }

    private static string GetLiquidacionAction(
        EntityEntry entry,
        LiquidacionHoraExtra liquidacion)
    {
        if (entry.State == EntityState.Added)
        {
            return liquidacion.Estado == EstadoLiquidacionHoraExtra.Procesada
                ? "Procesar liquidacion de horas extra"
                : "Crear liquidacion de horas extra";
        }

        if (entry.State == EntityState.Deleted)
        {
            return "Eliminar liquidacion de horas extra";
        }

        return IsChanged(entry, nameof(LiquidacionHoraExtra.Estado))
            ? liquidacion.Estado switch
            {
                EstadoLiquidacionHoraExtra.Procesada => "Procesar liquidacion de horas extra",
                EstadoLiquidacionHoraExtra.Anulada => "Anular liquidacion de horas extra",
                _ => "Cambiar estado de liquidacion"
            }
            : "Modificar liquidacion de horas extra";
    }

    private static string GetNotificacionAction(
        EntityEntry entry,
        Notificacion notificacion)
    {
        if (entry.State == EntityState.Added)
        {
            return "Crear notificacion";
        }

        if (entry.State == EntityState.Deleted)
        {
            return "Eliminar notificacion";
        }

        if (IsChanged(entry, nameof(Notificacion.FechaArchivado)) &&
            notificacion.FechaArchivado.HasValue)
        {
            return "Archivar notificacion";
        }

        return IsChanged(entry, nameof(Notificacion.FechaLectura)) &&
               notificacion.FechaLectura.HasValue
            ? "Leer notificacion"
            : "Modificar notificacion";
    }

    private static bool IsChanged(EntityEntry entry, string propertyName)
    {
        return entry.State == EntityState.Modified &&
               entry.Property(propertyName).IsModified;
    }

    private static bool ShouldIncludeProperty(PropertyEntry property)
    {
        if (property.IsTemporary)
        {
            return false;
        }

        var name = property.Metadata.Name;
        if (name.Equals("Id", StringComparison.OrdinalIgnoreCase) ||
            name.Equals("RowVersion", StringComparison.OrdinalIgnoreCase) ||
            name.Equals("FechaModificacion", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return !name.Contains("password", StringComparison.OrdinalIgnoreCase) &&
               !name.Contains("contrasena", StringComparison.OrdinalIgnoreCase) &&
               !name.Contains("contraseña", StringComparison.OrdinalIgnoreCase) &&
               !name.Contains("token", StringComparison.OrdinalIgnoreCase) &&
               !name.Contains("hash", StringComparison.OrdinalIgnoreCase) &&
               !name.Contains("secret", StringComparison.OrdinalIgnoreCase) &&
               !name.Contains("credencial", StringComparison.OrdinalIgnoreCase);
    }

    private static object? NormalizeValue(object? value)
    {
        return value is Enum enumValue ? enumValue.ToString() : value;
    }

    private static string? Serialize(IReadOnlyDictionary<string, object?> values)
    {
        return values.Count == 0 ? null : JsonSerializer.Serialize(values, JsonOptions);
    }

    private static int? GetFallbackUserId(EntityEntry entry)
    {
        return entry.Entity switch
        {
            UsuarioRol usuarioRol => usuarioRol.AsignadoPorUsuarioId,
            MovimientoBancoHoras movimiento when movimiento.AnuladoPorUsuarioId.HasValue =>
                movimiento.AnuladoPorUsuarioId,
            MovimientoBancoHoras movimiento => movimiento.CreadoPorUsuarioId,
            LiquidacionHoraExtra liquidacion when liquidacion.AnuladoPorUsuarioId.HasValue =>
                liquidacion.AnuladoPorUsuarioId,
            LiquidacionHoraExtra liquidacion when liquidacion.ProcesadoPorUsuarioId.HasValue =>
                liquidacion.ProcesadoPorUsuarioId,
            LiquidacionHoraExtra liquidacion => liquidacion.CreadoPorUsuarioId,
            SolicitudHoraExtra solicitud when solicitud.CanceladoPorUsuarioId.HasValue =>
                solicitud.CanceladoPorUsuarioId,
            SolicitudHoraExtra solicitud when solicitud.CumplimientoConfirmadoPorUsuarioId.HasValue =>
                solicitud.CumplimientoConfirmadoPorUsuarioId,
            SolicitudHoraExtra solicitud when solicitud.UsuarioRrhhAprobadorId.HasValue =>
                solicitud.UsuarioRrhhAprobadorId,
            SolicitudHoraExtra solicitud when solicitud.JefeSectorAprobadorId.HasValue =>
                solicitud.JefeSectorAprobadorId,
            Notificacion notificacion => notificacion.UsuarioDestinatarioId,
            _ => null
        };
    }

    internal sealed record PendingAuditoria(
        EntityEntry Entry,
        int? UsuarioId,
        string Accion,
        string Entidad,
        string? DatosAnteriores,
        string? DatosNuevos,
        string? DireccionIp,
        string? UserAgent)
    {
        public Auditoria ToEntity()
        {
            return new Auditoria
            {
                UsuarioId = UsuarioId,
                Accion = Accion,
                Entidad = Entidad,
                EntidadId = GetEntityId(Entry),
                DatosAnteriores = DatosAnteriores,
                DatosNuevos = DatosNuevos,
                FechaHoraUtc = DateTime.UtcNow,
                DireccionIp = NormalizeOptional(DireccionIp, 45),
                UserAgent = NormalizeOptional(UserAgent, 512),
                Resultado = "Exitoso"
            };
        }

        private static int? GetEntityId(EntityEntry entry)
        {
            if (entry.Entity is UsuarioRol usuarioRol)
            {
                return usuarioRol.UsuarioId;
            }

            var idProperty = entry.Metadata.FindProperty("Id");
            var idValue = idProperty?.PropertyInfo?.GetValue(entry.Entity);
            return idValue is int id ? id : null;
        }

        private static string? NormalizeOptional(string? value, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            var normalized = value.Trim();
            return normalized.Length <= maxLength ? normalized : normalized[..maxLength];
        }
    }
}
