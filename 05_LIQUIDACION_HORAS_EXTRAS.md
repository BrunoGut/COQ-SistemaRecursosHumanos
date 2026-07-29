# Liquidación de horas extras pagas

## Objetivo

Este módulo será utilizado principalmente por Recursos Humanos para procesar las solicitudes de horas extras pagas que fueron aprobadas y cumplidas.

La autorización y la liquidación son procesos diferentes. La solicitud conserva su estado de autorización y la liquidación registra si fue procesada para el pago.

## Entidad LiquidacionHoraExtra

Datos necesarios:

- Id.
- SolicitudHoraExtraId.
- EmpleadoId.
- Periodo.
- CantidadMinutos.
- Estado.
- FechaProcesamiento, opcional.
- ProcesadoPorUsuarioId, opcional.
- Observaciones, opcional.
- FechaCreacion.
- CreadoPorUsuarioId.
- FechaAnulacion, opcional.
- AnuladoPorUsuarioId, opcional.
- MotivoAnulacion, opcional.
- RowVersion.

## Estados de liquidación

- Pendiente.
- Procesada.
- Anulada.

## Reglas

- Solo las solicitudes de tipo Paga pueden liquidarse.
- La solicitud debe estar Cumplida.
- La cantidad a liquidar debe utilizar los minutos reales cuando estén disponibles.
- Si no existen minutos reales, deben usarse los minutos autorizados.
- Una solicitud no puede tener más de una liquidación activa.
- Recursos Humanos puede procesar liquidaciones.
- El administrador puede consultar e intervenir.
- Un empleado no puede procesar su propia liquidación.
- Una liquidación procesada no se modifica.
- Para corregirla debe anularse y generarse una nueva.
- La anulación requiere un motivo.
- Todas las acciones deben quedar auditadas.
- El empleado debe recibir una notificación al procesarse o anularse la liquidación.

## Endpoints para Recursos Humanos

### Listar solicitudes pendientes de liquidación

Debe mostrar solicitudes:

- De tipo Paga.
- En estado Cumplida.
- Sin liquidación procesada.

Debe permitir filtros por:

- Empleado.
- Legajo.
- Sector.
- Período.
- Fecha de cumplimiento.
- Jefe responsable.

### Crear liquidación

Genera una liquidación pendiente a partir de una solicitud cumplida.
Entonces, cuando una Solicitud de hora extra de tipo paga llega al estado de Cumplida, le debe aparecer al usuario de Recursos Humanos para crear la liquidacion.

### Procesar liquidación

Marca la liquidación como procesada e informa:

- Período.
- Fecha de procesamiento.
- Usuario que procesó.
- Cantidad de minutos.
- Observaciones.

### Procesar varias liquidaciones

Permite seleccionar varias solicitudes y procesarlas dentro del mismo período.

Cada solicitud debe conservar su liquidación individual.

### Consultar liquidaciones

Permite filtrar por:

- Empleado.
- Legajo.
- Sector.
- Período.
- Estado.
- Fecha de procesamiento.
- Usuario que procesó.

### Consultar liquidación por Id

Devuelve el detalle de la liquidación y la solicitud de origen.

### Anular liquidación

Requiere un motivo y conserva el registro original.

### Exportar información

Permite obtener el listado de liquidaciones por período para su posterior uso administrativo.

## Endpoints para empleados

### Consultar mis liquidaciones

Permite ver:

- Período.
- Cantidad de horas.
- Estado.
- Fecha de procesamiento.
- Solicitud relacionada.

## Endpoints para administradores

- Consultar todas las liquidaciones.
- Procesar liquidaciones.
- Anular liquidaciones.
- Consultar auditoría relacionada.
