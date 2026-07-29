# Modificaciones realizadas

## Usuarios, roles y sectores

- Se valido que un usuario no pueda tener mas de un rol activo.
  - Endpoint nuevo: no.
- Se valido que un usuario administrador no tenga sector asignado.
  - Endpoint nuevo: no.
- Se ajusto la base para permitir `SectorId = null` en administradores y se agrego una restriccion unica para roles activos por usuario.
  - Endpoint nuevo: no.

## Permisos de administrador

- El administrador puede tomar decisiones sobre solicitudes de cualquier sector, aunque sean propias.
  - Endpoint nuevo: no.
- El administrador puede aprobar la etapa pendiente actual de una solicitud de horas extras.
  - Endpoint nuevo: `POST /api/solicitudes-horas-extras/admin/{id}/aprobar`.
- El administrador puede rechazar la etapa pendiente actual de una solicitud de horas extras.
  - Endpoint nuevo: `POST /api/solicitudes-horas-extras/admin/{id}/rechazar`.
- Se ajusto `admin/{id}/aprobacion-rrhh` para aceptar solicitudes con jefe aprobado y RRHH pendiente.
  - Endpoint nuevo: no.
- El administrador puede marcar horas extras como cumplidas y luego liquidarlas, sean propias o de otros usuarios.
  - Endpoint nuevo: no.

## Permisos de RRHH

- RRHH puede aprobar, rechazar, cancelar solicitudes y gestionar liquidaciones propias.
  - Endpoint nuevo: `POST /api/solicitudes-horas-extras/rrhh/{id}/cancelar`.

## Solicitudes canceladas

- Se bloqueo cualquier decision de aprobacion o rechazo sobre solicitudes de horas extras canceladas.
  - Endpoint nuevo: no.

## Liquidaciones

- Las liquidaciones toman el sector desde la solicitud de hora extra, no desde el sector actual del usuario.
  - Endpoint nuevo: no.
