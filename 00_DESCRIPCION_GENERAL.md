# Sistema de autorización de horas extras

## Objetivo

El sistema permitirá registrar, autorizar, cumplir, liquidar y compensar horas extras realizadas por los empleados del Centro de Ojos Quilmes.

También deberá conservar el historial de cada solicitud, registrar las acciones realizadas por los usuarios y mostrar notificaciones internas según los cambios producidos.

## Módulos principales

- Usuarios, roles, sectores y jefes.
- Autenticación.
- Solicitudes de horas extras.
- Banco de horas compensatorias.
- Solicitudes de uso de horas compensatorias.
- Liquidación de horas extras pagas.
- Notificaciones internas.
- Historial y auditoría.

## Reglas generales

- Un empleado puede crear solicitudes únicamente para sí mismo.
- Un administrador puede crear solicitudes en nombre de otro empleado.
- Una solicitud será visible para todos los jefes asignados al empleado.
- El primer jefe que apruebe o rechace la solicitud quedará registrado como responsable.
- Nadie puede aprobar su propia solicitud.
- Un administrador puede aprobar solicitudes siempre que no sean propias.
- Un empleado puede cancelar una solicitud mientras se encuentre pendiente.
- Una solicitud aprobada o rechazada solamente puede ser cancelada por un administrador.
- Las solicitudes rechazadas deben incluir un motivo.
- Se pueden registrar varias solicitudes pendientes para fechas diferentes.
- No se permiten solicitudes del mismo empleado cuyos horarios se superpongan.
- La cantidad de minutos debe calcularse automáticamente a partir de la hora de entrada y salida.
- Se deben contemplar turnos que finalicen al día siguiente.
- No se descuentan pausas ni descansos.
- Las fechas técnicas deben almacenarse en UTC.
- Los registros transaccionales no deben eliminarse físicamente.
- Las solicitudes se cancelan y los movimientos se anulan mediante acciones registradas.
- Los usuarios y sectores pueden desactivarse sin perder su información histórica.

## Sobre RowVersion

`RowVersion` es un dato interno utilizado para detectar si dos personas intentan modificar el mismo registro al mismo tiempo.

Por ejemplo, si dos jefes abren una solicitud pendiente y ambos intentan aprobarla, el sistema debe aceptar solamente la primera acción y rechazar la segunda porque la solicitud ya fue modificada.

No es un dato que el usuario deba completar ni visualizar. Su finalidad es evitar que una modificación sobrescriba otra por error.
