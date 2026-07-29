# Notificaciones internas

## Objetivo

Este módulo mostrará avisos dentro del sistema cuando se produzcan cambios relevantes.

No se enviarán correos electrónicos ni mensajes externos.

## Entidad Notificacion

Datos necesarios:

- Id.
- UsuarioDestinatarioId.
- Tipo.
- Titulo.
- Mensaje.
- EntidadRelacionada.
- EntidadRelacionadaId.
- FechaCreacion.
- FechaLectura, opcional.
- FechaArchivado, opcional.

Una notificación se considera no leída cuando FechaLectura está vacía.

## Tipos iniciales

- SolicitudHoraExtraCreada.
- SolicitudHoraExtraAprobada.
- SolicitudHoraExtraRechazada.
- SolicitudHoraExtraCancelada.
- SolicitudHoraExtraCumplida.
- SolicitudUsoHorasCreada.
- SolicitudUsoHorasAprobada.
- SolicitudUsoHorasRechazada.
- SolicitudUsoHorasCancelada.
- MovimientoBancoHorasCreado.
- MovimientoBancoHorasAnulado.
- LiquidacionProcesada.
- LiquidacionAnulada.
- UsuarioModificado.
- AsignacionJefeModificada.

## Reglas de generación

### Al crear una solicitud de horas extras

Se notifica a:

- Todos los jefes activos del empleado.
- Administradores, cuando corresponda según la configuración.

### Al aprobar o rechazar una solicitud

Se notifica a:

- Empleado.
- Otros responsables que deban conocer el cambio.
- Recursos Humanos cuando la solicitud aprobada requiera una acción posterior.

### Al marcar una solicitud como cumplida

Si es paga, se notifica a Recursos Humanos.

Si es compensatoria, se notifica al empleado cuando se genera el crédito.

### Al cancelar una solicitud

Se notifica al empleado, a los jefes relacionados y al área que pudiera estar procesándola.

### Al crear una solicitud de uso de horas

Se notifica a todos los jefes del empleado.

### Al aprobar o rechazar el uso

Se notifica al empleado.

### Al procesar una liquidación

Se notifica al empleado.

### Al modificar el banco de horas

Se notifica al empleado cuando se registra un crédito, débito, ajuste o anulación.

## Endpoints

### Listar mis notificaciones

Debe permitir filtrar por:

- Leídas.
- No leídas.
- Tipo.
- Fecha.
- Entidad relacionada.

### Consultar cantidad de notificaciones no leídas

Devuelve el total para mostrarlo en la campana del sistema.

### Consultar notificación por Id

Devuelve el detalle y la referencia a la entidad relacionada.

### Marcar notificación como leída

Registra la fecha de lectura.

### Marcar todas como leídas

Marca todas las notificaciones pendientes del usuario.

### Archivar notificación

Permite ocultarla del listado principal sin eliminarla.

### Listar notificaciones archivadas

Permite consultar avisos anteriores.

## Comportamiento esperado en el frontend

- Mostrar una campana con el total no leído.
- Mostrar las notificaciones más recientes.
- Permitir abrir directamente la solicitud, liquidación o movimiento relacionado.
- Actualizar las notificaciones al iniciar sesión y al ingresar a las pantallas principales.
- Puede realizarse una consulta periódica mientras el usuario mantiene abierta la aplicación.
