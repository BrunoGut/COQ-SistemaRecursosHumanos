# Banco de horas compensatorias

## Objetivo

Este módulo permitirá registrar los créditos y débitos de horas compensatorias de cada empleado, consultar su saldo y mantener el detalle completo de todos los movimientos.

El saldo no debe depender únicamente de un valor editable. Debe obtenerse a partir de los movimientos registrados.

## Entidad MovimientoBancoHoras

Datos necesarios:

- Id.
- EmpleadoId.
- SolicitudHoraExtraId, opcional.
- SolicitudUsoHorasCompensatoriasId, opcional.
- TipoMovimiento.
- CantidadMinutos.
- FechaMovimiento.
- Motivo.
- Observaciones, opcional.
- CreadoPorUsuarioId.
- FechaCreacion.
- Anulado.
- AnuladoPorUsuarioId, opcional.
- FechaAnulacion, opcional.
- MotivoAnulacion, opcional.
- MovimientoRelacionadoId, opcional.

## Tipos de movimiento

- Credito.
- Debito.
- AjustePositivo.
- AjusteNegativo.
- Reversion.

## Reglas

- Un crédito aumenta el saldo.
- Un débito disminuye el saldo.
- Los ajustes permiten incorporar saldos históricos o corregir diferencias.
- Una reversión debe relacionarse con el movimiento original.
- Los movimientos no se eliminan ni se modifican una vez confirmados.
- Para corregir un error se debe anular o generar un movimiento inverso.
- No se puede registrar un débito mayor al saldo disponible, salvo una autorización administrativa expresamente permitida.
- Una solicitud de hora extra compensatoria cumplida debe generar un crédito.
- El crédito debe usar la cantidad de minutos reales cuando existan.
- Si no se cargaron minutos reales, se utilizan los minutos autorizados.
- Una solicitud de uso aprobada debe generar un débito.
- El sistema debe evitar generar dos veces el movimiento correspondiente a la misma solicitud.
- Todos los movimientos deben quedar auditados.

## Cálculo del saldo

El saldo se calcula sumando:

- Créditos.
- Ajustes positivos.

Y restando:

- Débitos.
- Ajustes negativos.

Los movimientos anulados no deben formar parte del saldo vigente.

## Endpoints para empleados

### Consultar mi saldo

Devuelve:

- Saldo total en minutos.
- Saldo expresado en horas y minutos.
- Créditos acumulados.
- Débitos acumulados.

### Consultar mis movimientos

Permite filtrar por:

- Fecha desde y hasta.
- Tipo de movimiento.
- Solicitud relacionada.
- Movimientos vigentes o anulados.

## Endpoints para Recursos Humanos

### Consultar saldo de empleado

Permite buscar por empleado o legajo.

### Listar saldos

Muestra el saldo de todos los empleados y permite filtrar por:

- Sector.
- Empleado.
- Legajo.
- Saldo positivo, cero o negativo.

### Registrar ajuste positivo

Permite agregar minutos al banco indicando motivo y observaciones.

### Registrar ajuste negativo

Permite descontar minutos indicando motivo y observaciones.

### Registrar saldo inicial

Permite cargar el saldo previo a la implementación del sistema.

### Anular movimiento

Permite anular un movimiento indicando el motivo.

Cuando corresponda, debe generarse una reversión para mantener la trazabilidad.

### Consultar detalle de movimiento

Devuelve el movimiento, la solicitud relacionada, el usuario que lo creó y su estado.

## Endpoints para administradores

El administrador puede realizar las mismas consultas y acciones que Recursos Humanos, además de intervenir en casos excepcionales y consultar la auditoría completa.
