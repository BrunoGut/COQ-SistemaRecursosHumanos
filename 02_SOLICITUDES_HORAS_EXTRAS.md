# Solicitudes de horas extras

## Objetivo

Este módulo permitirá que los empleados registren solicitudes de horas extras. Las solicitudes deberán ser aprobadas primero por un jefe del sector y luego por un usuario de Recursos Humanos. También podrán ser rechazadas, canceladas y, una vez realizadas las horas, marcadas como cumplidas.

## Entidad SolicitudHoraExtra

Datos necesarios:

- Id.
- EmpleadoId.
- SectorId.
- JefeSectorAprobadorId, opcional.
- EstadoAprobacionJefeSector.
- FechaAprobacionJefeSector, opcional.
- MotivoRechazoJefeSector, opcional.
- UsuarioRrhhAprobadorId, opcional.
- EstadoAprobacionRrhh.
- FechaAprobacionRrhh, opcional.
- MotivoRechazoRrhh, opcional.
- Fecha.
- HoraEntrada.
- HoraSalida.
- CantidadMinutos.
- DescripcionTareas.
- TipoCompensacion.
- Estado.
- ObservacionesEmpleado, opcional.
- FechaSolicitud.
- FechaCancelacion, opcional.
- CanceladoPorUsuarioId, opcional.
- MotivoCancelacion, opcional.
- HoraEntradaReal, opcional.
- HoraSalidaReal, opcional.
- CantidadMinutosReal, opcional.
- FechaCumplimiento, opcional.
- CumplimientoConfirmadoPorUsuarioId, opcional.
- RowVersion.

## Tipo de compensación

Valores:

- Paga.
- Compensatoria.

## Estados de aprobación del jefe de sector

Valores:

- Pendiente.
- Aprobada.
- Rechazada.

## Estados de aprobación de Recursos Humanos

Valores:

- Pendiente.
- Aprobada.
- Rechazada.

## Estados de la solicitud

Valores:

- PendienteAprobacionJefeSector.
- PendienteAprobacionRrhh.
- Aprobada.
- Rechazada.
- Cancelada.
- Cumplida.

## Significado de Cumplida

Una solicitud aprobada indica que las horas fueron autorizadas por el jefe de sector y por Recursos Humanos.

Una solicitud cumplida indica que las horas fueron efectivamente trabajadas.

Al marcarla como cumplida deben registrarse, cuando corresponda:

- Hora de entrada real.
- Hora de salida real.
- Cantidad de minutos reales.
- Usuario que confirmó el cumplimiento.
- Fecha y hora de confirmación.

La cantidad real puede coincidir con la autorizada o ser diferente. Cualquier diferencia debe quedar registrada en el historial y en auditoría.

## Reglas

- El empleado crea solicitudes para sí mismo.
- El administrador puede crear una solicitud en nombre de otro empleado.
- El sector se obtiene del empleado al momento de crear la solicitud.
- La solicitud recién creada queda en estado PendienteAprobacionJefeSector.
- La solicitud queda visible para todos los jefes activos asignados al empleado.
- El primer jefe de sector que actúe queda registrado en JefeSectorAprobadorId.
- Si el jefe de sector aprueba, EstadoAprobacionJefeSector pasa a Aprobada y la solicitud queda en PendienteAprobacionRrhh.
- Si el jefe de sector rechaza, EstadoAprobacionJefeSector pasa a Rechazada y la solicitud queda en Rechazada.
- Recursos Humanos solamente puede actuar después de la aprobación del jefe de sector.
- El usuario de Recursos Humanos que actúe queda registrado en UsuarioRrhhAprobadorId.
- Si Recursos Humanos aprueba, EstadoAprobacionRrhh pasa a Aprobada y la solicitud queda en Aprobada.
- Si Recursos Humanos rechaza, EstadoAprobacionRrhh pasa a Rechazada y la solicitud queda en Rechazada.
- La solicitud se considera autorizada únicamente cuando cuenta con ambas aprobaciones.
- Cada rechazo debe incluir el motivo correspondiente.
- Nadie puede aprobar su propia solicitud.
- Un administrador puede intervenir excepcionalmente en la etapa del jefe de sector.
- Un administrador solo puede intervenir en la etapa de Recursos Humanos si también posee ese rol o permiso.
- Cuando un administrador interviene, debe quedar registrado en el campo correspondiente a la etapa que está resolviendo.
- El empleado puede cancelar una solicitud mientras se encuentre en PendienteAprobacionJefeSector o PendienteAprobacionRrhh.
- El empleado solo puede modificar una solicitud mientras se encuentre en PendienteAprobacionJefeSector y ningún jefe haya actuado.
- Un administrador puede cancelar solicitudes pendientes, aprobadas o rechazadas.
- La cancelación de una solicitud que ya tuvo alguna aprobación debe exigir un motivo.
- Una solicitud cumplida no puede cancelarse sin una acción administrativa especial.
- No se permiten dos solicitudes activas del mismo empleado cuyos horarios se superpongan.
- Las solicitudes rechazadas o canceladas no bloquean la creación de una nueva solicitud en el mismo horario.
- La cantidad de minutos se calcula automáticamente.
- Deben contemplarse horarios que terminen al día siguiente.
- No se descuentan pausas.
- Una solicitud aprobada no se modifica; debe cancelarse y generarse una nueva.
- Solo una solicitud en estado Aprobada puede marcarse como Cumplida.
- El jefe de sector, Recursos Humanos o un administrador pueden marcar una solicitud aprobada como Cumplida.
- No puede marcarse como cumplida si falta la aprobación del jefe de sector o de Recursos Humanos.
- Al pasar una solicitud compensatoria a Cumplida se genera el crédito correspondiente en el banco de horas.
- Al pasar una solicitud paga a Cumplida queda disponible para el módulo de liquidación.

## Endpoints para empleados

### Crear solicitud

Permite registrar:

- Fecha.
- Hora de entrada.
- Hora de salida.
- Descripción de tareas.
- Tipo de compensación.
- Observaciones opcionales.

El sistema calcula la cantidad de minutos, asigna el sector y determina los jefes correspondientes.

### Listar mis solicitudes

Debe permitir filtrar por:

- Fecha desde y hasta.
- Estado.
- Tipo de compensación.
- Sector.
- Estado de aprobación del jefe de sector.
- Estado de aprobación de Recursos Humanos.

### Consultar mi solicitud por Id

Devuelve todos los datos, ambas aprobaciones, el historial y la información de cancelación o cumplimiento.

### Modificar solicitud pendiente

Permite modificar una solicitud únicamente mientras se encuentre en PendienteAprobacionJefeSector y ningún jefe haya actuado.

### Cancelar solicitud pendiente

Permite al empleado cancelar su solicitud mientras se encuentre pendiente de aprobación.

Puede indicar opcionalmente un motivo.

## Endpoints para jefes de sector

### Listar solicitudes pendientes de mis empleados

Muestra las solicitudes de los empleados asignados al jefe que se encuentren en PendienteAprobacionJefeSector.

Debe permitir filtros por:

- Empleado.
- Legajo.
- Fecha.
- Sector.
- Tipo de compensación.

### Consultar solicitud

Devuelve el detalle completo y el historial.

### Aprobar solicitud como jefe de sector

Registra al primer jefe de sector que actúa, cambia EstadoAprobacionJefeSector a Aprobada y cambia el estado general a PendienteAprobacionRrhh.

La solicitud todavía no se considera completamente autorizada.

### Rechazar solicitud como jefe de sector

Cambia EstadoAprobacionJefeSector a Rechazada, registra el jefe que actuó, exige MotivoRechazoJefeSector y cambia el estado general a Rechazada.

### Marcar solicitud como cumplida

Registra que las horas fueron efectivamente trabajadas.

La solicitud debe encontrarse en estado Aprobada.

Debe permitir cargar las horas reales cuando difieran de las autorizadas.

El usuario que confirma queda registrado en CumplimientoConfirmadoPorUsuarioId.

## Endpoints para Recursos Humanos

### Listar solicitudes pendientes de aprobación de Recursos Humanos

Muestra las solicitudes que ya fueron aprobadas por el jefe de sector y se encuentran en PendienteAprobacionRrhh.

Debe permitir filtros por:

- Empleado.
- Legajo.
- Sector.
- Jefe de sector aprobador.
- Fecha.
- Tipo de compensación.
- Fecha de aprobación del jefe.

### Consultar solicitud

Devuelve el detalle completo, la aprobación del jefe de sector y el historial.

### Aprobar solicitud como Recursos Humanos

Cambia EstadoAprobacionRrhh a Aprobada, registra UsuarioRrhhAprobadorId y FechaAprobacionRrhh, y cambia el estado general a Aprobada.

### Rechazar solicitud como Recursos Humanos

Cambia EstadoAprobacionRrhh a Rechazada, exige MotivoRechazoRrhh y cambia el estado general a Rechazada.

### Marcar solicitud como cumplida

Permite a Recursos Humanos confirmar que las horas fueron efectivamente trabajadas.

La solicitud debe encontrarse en estado Aprobada.

## Endpoints para administradores

### Crear solicitud para otro empleado

Permite registrar una solicitud en nombre de un empleado.

### Listar todas las solicitudes

Permite filtros por:

- Empleado.
- Legajo.
- Sector.
- Jefe de sector aprobador.
- Usuario de Recursos Humanos aprobador.
- Fecha.
- Estado.
- Tipo de compensación.
- Estado de aprobación del jefe.
- Estado de aprobación de Recursos Humanos.
- Fecha de solicitud.
- Fecha de aprobación del jefe.
- Fecha de aprobación de Recursos Humanos.

### Resolver aprobación de jefe de sector

Permite al administrador intervenir excepcionalmente en la etapa del jefe de sector, excepto sobre solicitudes propias.

### Resolver aprobación de Recursos Humanos

Permite intervenir en la etapa de Recursos Humanos únicamente cuando el administrador también posea el rol o permiso correspondiente.

### Cancelar solicitud

Permite cancelar solicitudes pendientes, aprobadas o rechazadas.

Debe requerir un motivo cuando la solicitud ya tuvo alguna aprobación o resolución.

### Marcar como cumplida

Permite confirmar el cumplimiento en casos administrativos.

La solicitud debe encontrarse en estado Aprobada.

## Historial de solicitud

Cada acción debe generar un registro en HistorialSolicitud.

Datos necesarios:

- Id.
- SolicitudHoraExtraId.
- EstadoAnterior.
- EstadoNuevo.
- Accion.
- RealizadoPorUsuarioId.
- FechaHora.
- Comentario.

Acciones iniciales:

- Creada.
- Modificada.
- AprobadaPorJefeSector.
- RechazadaPorJefeSector.
- EnviadaARecursosHumanos.
- AprobadaPorRecursosHumanos.
- RechazadaPorRecursosHumanos.
- CanceladaPorEmpleado.
- CanceladaPorAdministrador.
- MarcadaComoCumplida.
- HorarioRealModificado.

## Endpoints de historial

- Consultar historial de una solicitud.
- Buscar movimientos por empleado.
- Buscar movimientos por usuario que realizó la acción.
- Buscar por fecha.
- Buscar por tipo de acción.
- Buscar por estado anterior o nuevo.
