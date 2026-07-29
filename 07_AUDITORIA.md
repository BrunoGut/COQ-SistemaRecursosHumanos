# Auditoría del sistema

## Objetivo

Este módulo registrará quién realizó cada acción, sobre qué información, en qué fecha y horario, y cuáles fueron los valores anteriores y nuevos.

La auditoría es independiente del historial visible de una solicitud.

## Entidad Auditoria

Datos necesarios:

- Id.
- UsuarioId, opcional para eventos sin sesión iniciada.
- Accion.
- Entidad.
- EntidadId, opcional.
- DatosAnteriores, opcional.
- DatosNuevos, opcional.
- FechaHoraUtc.
- DireccionIp, opcional.
- UserAgent, opcional.
- Resultado.
- DetalleError, opcional.

## Acciones mínimas a registrar

### Acceso

- Inicio de sesión exitoso.
- Inicio de sesión fallido.
- Cierre de sesión.
- Cambio de contraseña.
- Restablecimiento de contraseña.

### Usuarios y permisos

- Creación de usuario.
- Modificación de usuario.
- Activación o desactivación.
- Asignación o eliminación de rol.
- Cambio de sector.
- Asignación automática de jefes.

### Solicitudes

- Creación.
- Modificación.
- Aprobación.
- Rechazo.
- Cancelación.
- Marcación como cumplida.
- Modificación de horas reales.

### Banco de horas

- Creación de crédito.
- Creación de débito.
- Ajuste positivo.
- Ajuste negativo.
- Anulación.
- Reversión.

### Solicitudes de uso

- Creación.
- Aprobación.
- Rechazo.
- Cancelación.
- Marcación como utilizada.

### Liquidaciones

- Creación.
- Procesamiento.
- Procesamiento masivo.
- Anulación.

### Notificaciones

- Creación.
- Lectura.
- Archivado.

## Reglas

- Los registros de auditoría no deben modificarse ni eliminarse desde el sistema.
- No deben almacenarse contraseñas, hashes, tokens ni credenciales.
- Los datos anteriores y nuevos pueden guardarse en un formato estructurado.
- Debe registrarse tanto el resultado exitoso como los errores relevantes.
- Las fechas deben almacenarse en UTC.
- La auditoría debe poder relacionarse con el usuario y la entidad afectada.
- Un fallo al guardar una auditoría crítica no debe pasar inadvertido.

## Endpoints para administradores

### Consultar auditoría

Permite filtrar por:

- Usuario.
- Acción.
- Entidad.
- EntidadId.
- Fecha desde y hasta.
- Resultado.
- Dirección IP.

### Consultar registro por Id

Devuelve el detalle completo del evento.

### Consultar auditoría de una entidad

Devuelve todas las acciones relacionadas con una solicitud, usuario, liquidación o movimiento.

### Exportar auditoría

Permite obtener registros filtrados para revisión interna.

## Endpoints para Recursos Humanos

Puede consultar la auditoría relacionada con:

- Liquidaciones.
- Banco de horas.
- Solicitudes de uso de horas.
- Solicitudes procesadas por Recursos Humanos.

No debe acceder a eventos técnicos o de seguridad que correspondan únicamente al administrador.
