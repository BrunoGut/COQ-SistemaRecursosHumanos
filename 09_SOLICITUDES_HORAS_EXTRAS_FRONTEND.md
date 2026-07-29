# Solicitudes de horas extras - instrucciones para frontend

## Objetivo

Este documento define las instrucciones para desarrollar el modulo frontend de solicitudes de horas extras usando el contrato actual del backend.

Debe cubrir:

- Alta, listado, edicion, cancelacion y consulta de solicitudes propias.
- Aprobacion o rechazo por jefe de sector.
- Aprobacion o rechazo por Recursos Humanos.
- Gestion administrativa.
- Confirmacion de cumplimiento.
- Consulta de historial.

Para autenticacion, manejo de sesion y roles base, usar tambien `08_AUTH_FRONTEND.md`.

## Base API

En desarrollo, la API puede correr en:

- `http://localhost:5026`
- `https://localhost:7117`

Swagger esta disponible en ambiente `Development` en:

- `http://localhost:5026/swagger`
- `https://localhost:7117/swagger`

Todas las rutas del modulo cuelgan de:

```text
/api/solicitudes-horas-extras
```

El backend tiene CORS configurado para:

```text
http://localhost:5173
```

## Reglas generales de integracion

Todos los endpoints requieren:

```http
Authorization: Bearer {token}
```

Para requests con JSON:

```http
Content-Type: application/json
```

El token debe tratarse como opaco. No decodificarlo ni depender de su estructura interna.

Los DTOs C# usan PascalCase, pero ASP.NET Core serializa normalmente en camelCase. Los ejemplos de este documento usan camelCase.

## Fechas, horas y enums

### DateOnly

Enviar fechas como string local en formato:

```text
YYYY-MM-DD
```

Ejemplo:

```json
"fecha": "2026-07-18"
```

No construir estas fechas con `Date.toISOString()` si vienen de un input local, porque puede cambiar el dia por zona horaria. Mantenerlas como string `YYYY-MM-DD`.

### TimeOnly

Enviar horas como string:

```text
HH:mm:ss
```

Ejemplo:

```json
"horaEntrada": "18:00:00",
"horaSalida": "21:30:00"
```

Si el input HTML devuelve `HH:mm`, normalizar agregando `:00` antes de enviar.

### DateTime

Los campos `fechaSolicitud`, `fechaAprobacionJefeSector`, `fechaAprobacionRrhh`, `fechaCancelacion`, `fechaCumplimiento` y `fechaHora` llegan como DateTime. Mostrarlos en zona local solo en la capa de presentacion.

### Enums

El backend actual no configura `JsonStringEnumConverter`, por lo que el frontend debe enviar y esperar enums como numeros.

```ts
export const TipoCompensacionHoraExtra = {
  Paga: 1,
  Compensatoria: 2
} as const;

export const EstadoSolicitudHoraExtra = {
  PendienteAprobacionJefeSector: 1,
  PendienteAprobacionRrhh: 2,
  Aprobada: 3,
  Rechazada: 4,
  Cancelada: 5,
  Cumplida: 6
} as const;

export const EstadoAprobacion = {
  Pendiente: 1,
  Aprobada: 2,
  Rechazada: 3
} as const;

export const AccionHistorialSolicitudHoraExtra = {
  Creada: 1,
  Modificada: 2,
  AprobadaPorJefeSector: 3,
  RechazadaPorJefeSector: 4,
  EnviadaARecursosHumanos: 5,
  AprobadaPorRecursosHumanos: 6,
  RechazadaPorRecursosHumanos: 7,
  CanceladaPorEmpleado: 8,
  CanceladaPorAdministrador: 9,
  MarcadaComoCumplida: 10,
  HorarioRealModificado: 11
} as const;
```

Crear mapas de labels en frontend, no mostrar numeros crudos en UI.

## Roles y permisos de UI

Roles disponibles:

- `Empleado`
- `Jefe`
- `RecursosHumanos`
- `Administrador`

Reglas de navegacion:

- Cualquier usuario autenticado puede usar "Mis solicitudes".
- `Jefe` puede acceder a bandeja de aprobacion del jefe de sector.
- `RecursosHumanos` puede acceder a bandeja de aprobacion RRHH y marcar solicitudes aprobadas como cumplidas.
- `Administrador` puede acceder a gestion administrativa.
- La accion administrativa de aprobacion RRHH debe mostrarse solo si el usuario tiene `Administrador` y `RecursosHumanos`, porque el servicio backend exige ambos.
- La busqueda global de historial debe mostrarse a `Administrador` o `RecursosHumanos`.

No usar solo permisos de UI como seguridad. El backend sigue siendo la autoridad.

## Tipos TypeScript sugeridos

```ts
type TipoCompensacionHoraExtraValue = 1 | 2;
type EstadoSolicitudHoraExtraValue = 1 | 2 | 3 | 4 | 5 | 6;
type EstadoAprobacionValue = 1 | 2 | 3;
type AccionHistorialSolicitudHoraExtraValue =
  | 1 | 2 | 3 | 4 | 5 | 6
  | 7 | 8 | 9 | 10 | 11;

export type CreateSolicitudHoraExtraRequest = {
  fecha: string;
  horaEntrada: string;
  horaSalida: string;
  descripcionTareas: string;
  tipoCompensacion: TipoCompensacionHoraExtraValue;
  observacionesEmpleado?: string | null;
};

export type CreateSolicitudHoraExtraAdminRequest =
  CreateSolicitudHoraExtraRequest & {
    empleadoId: number;
  };

export type UpdateSolicitudHoraExtraRequest = CreateSolicitudHoraExtraRequest;

export type CancelSolicitudHoraExtraRequest = {
  motivo?: string | null;
};

export type RechazarSolicitudHoraExtraRequest = {
  motivo: string;
};

export type ResolverAprobacionSolicitudHoraExtraRequest = {
  aprobada: boolean;
  motivoRechazo?: string | null;
};

export type MarcarSolicitudHoraExtraCumplidaRequest = {
  horaEntradaReal?: string | null;
  horaSalidaReal?: string | null;
  comentario?: string | null;
};

export type SolicitudHoraExtraListItem = {
  id: number;
  empleadoId: number;
  empleado: string;
  legajo: string;
  sectorId: number;
  sector: string;
  fecha: string;
  horaEntrada: string;
  horaSalida: string;
  cantidadMinutos: number;
  tipoCompensacion: TipoCompensacionHoraExtraValue;
  estado: EstadoSolicitudHoraExtraValue;
  estadoAprobacionJefeSector: EstadoAprobacionValue;
  estadoAprobacionRrhh: EstadoAprobacionValue;
  fechaSolicitud: string;
};

export type SolicitudHoraExtraDetails = SolicitudHoraExtraListItem & {
  jefeSectorAprobadorId?: number | null;
  jefeSectorAprobador?: string | null;
  fechaAprobacionJefeSector?: string | null;
  motivoRechazoJefeSector?: string | null;
  usuarioRrhhAprobadorId?: number | null;
  usuarioRrhhAprobador?: string | null;
  fechaAprobacionRrhh?: string | null;
  motivoRechazoRrhh?: string | null;
  descripcionTareas: string;
  observacionesEmpleado?: string | null;
  fechaCancelacion?: string | null;
  canceladoPorUsuarioId?: number | null;
  canceladoPorUsuario?: string | null;
  motivoCancelacion?: string | null;
  horaEntradaReal?: string | null;
  horaSalidaReal?: string | null;
  cantidadMinutosReal?: number | null;
  fechaCumplimiento?: string | null;
  cumplimientoConfirmadoPorUsuarioId?: number | null;
  cumplimientoConfirmadoPorUsuario?: string | null;
  historial: HistorialSolicitudHoraExtra[];
};

export type HistorialSolicitudHoraExtra = {
  id: number;
  solicitudHoraExtraId: number;
  empleadoId: number;
  empleado: string;
  estadoAnterior?: EstadoSolicitudHoraExtraValue | null;
  estadoNuevo: EstadoSolicitudHoraExtraValue;
  accion: AccionHistorialSolicitudHoraExtraValue;
  realizadoPorUsuarioId: number;
  realizadoPorUsuario: string;
  fechaHora: string;
  comentario?: string | null;
};

export type ProblemDetails = {
  status?: number;
  title?: string;
  detail?: string;
};
```

## Endpoints

### Empleado

| Metodo | Ruta | Uso |
| --- | --- | --- |
| `POST` | `/api/solicitudes-horas-extras` | Crear solicitud propia |
| `GET` | `/api/solicitudes-horas-extras/mis` | Listar solicitudes propias |
| `GET` | `/api/solicitudes-horas-extras/mis/{id}` | Consultar detalle propio |
| `PUT` | `/api/solicitudes-horas-extras/mis/{id}` | Modificar solicitud propia editable |
| `POST` | `/api/solicitudes-horas-extras/mis/{id}/cancelar` | Cancelar solicitud propia pendiente |

Filtros de `GET /mis`:

- `fechaDesde`
- `fechaHasta`
- `estado`
- `tipoCompensacion`
- `sectorId`
- `estadoAprobacionJefeSector`
- `estadoAprobacionRrhh`

### Jefe de sector

| Metodo | Ruta | Rol | Uso |
| --- | --- | --- | --- |
| `GET` | `/api/solicitudes-horas-extras/jefe-sector/pendientes` | `Jefe` | Listar pendientes del jefe |
| `GET` | `/api/solicitudes-horas-extras/jefe-sector/{id}` | `Jefe` | Consultar solicitud visible para el jefe |
| `POST` | `/api/solicitudes-horas-extras/jefe-sector/{id}/aprobar` | `Jefe` | Aprobar como jefe |
| `POST` | `/api/solicitudes-horas-extras/jefe-sector/{id}/rechazar` | `Jefe` | Rechazar como jefe |
| `POST` | `/api/solicitudes-horas-extras/jefe-sector/{id}/cumplir` | `Jefe` | Marcar como cumplida |

Filtros de `GET /jefe-sector/pendientes`:

- `empleadoId`
- `legajo`
- `fecha`
- `sectorId`
- `tipoCompensacion`

### Recursos Humanos

| Metodo | Ruta | Rol | Uso |
| --- | --- | --- | --- |
| `GET` | `/api/solicitudes-horas-extras/rrhh/pendientes` | `RecursosHumanos` | Listar pendientes de RRHH |
| `GET` | `/api/solicitudes-horas-extras/rrhh/{id}` | `RecursosHumanos` | Consultar solicitud visible para RRHH |
| `POST` | `/api/solicitudes-horas-extras/rrhh/{id}/aprobar` | `RecursosHumanos` | Aprobar como RRHH |
| `POST` | `/api/solicitudes-horas-extras/rrhh/{id}/rechazar` | `RecursosHumanos` | Rechazar como RRHH |
| `POST` | `/api/solicitudes-horas-extras/rrhh/{id}/cumplir` | `RecursosHumanos` | Marcar como cumplida |

Filtros de `GET /rrhh/pendientes`:

- `empleadoId`
- `legajo`
- `sectorId`
- `jefeSectorAprobadorId`
- `fecha`
- `tipoCompensacion`
- `fechaAprobacionJefeSector`

### Administrador

| Metodo | Ruta | Rol | Uso |
| --- | --- | --- | --- |
| `POST` | `/api/solicitudes-horas-extras/admin` | `Administrador` | Crear solicitud para otro empleado |
| `GET` | `/api/solicitudes-horas-extras/admin` | `Administrador` | Listar todas las solicitudes |
| `POST` | `/api/solicitudes-horas-extras/admin/{id}/aprobar` | `Administrador` | Aprobar la instancia pendiente actual |
| `POST` | `/api/solicitudes-horas-extras/admin/{id}/rechazar` | `Administrador` | Rechazar la instancia pendiente actual |
| `POST` | `/api/solicitudes-horas-extras/admin/{id}/aprobacion-jefe-sector` | `Administrador` | Resolver aprobacion del jefe |
| `POST` | `/api/solicitudes-horas-extras/admin/{id}/aprobacion-rrhh` | `Administrador` | Resolver aprobacion RRHH |
| `POST` | `/api/solicitudes-horas-extras/admin/{id}/cancelar` | `Administrador` | Cancelar solicitud |
| `POST` | `/api/solicitudes-horas-extras/admin/{id}/cumplir` | `Administrador` | Marcar como cumplida |

Filtros de `GET /admin`:

- `empleadoId`
- `legajo`
- `sectorId`
- `jefeSectorAprobadorId`
- `usuarioRrhhAprobadorId`
- `fecha`
- `estado`
- `tipoCompensacion`
- `estadoAprobacionJefeSector`
- `estadoAprobacionRrhh`
- `fechaSolicitud`
- `fechaAprobacionJefeSector`
- `fechaAprobacionRrhh`

### Historial

| Metodo | Ruta | Rol | Uso |
| --- | --- | --- | --- |
| `GET` | `/api/solicitudes-horas-extras/{id}/historial` | Autenticado con acceso a la solicitud | Historial de una solicitud |
| `GET` | `/api/solicitudes-horas-extras/historial` | `Administrador` o `RecursosHumanos` | Busqueda global de historial |

Filtros de `GET /historial`:

- `empleadoId`
- `realizadoPorUsuarioId`
- `fechaDesde`
- `fechaHasta`
- `accion`
- `estadoAnterior`
- `estadoNuevo`

## Endpoints auxiliares utiles

Para filtros y selects:

| Metodo | Ruta | Uso |
| --- | --- | --- |
| `GET` | `/api/sectores?activo=true` | Select de sectores activos |
| `GET` | `/api/usuarios?activo=true` | Buscar empleados o aprobadores |
| `GET` | `/api/usuarios/{id}/empleados` | Empleados asociados a un jefe |
| `GET` | `/api/sectores/{id}/empleados` | Empleados de un sector |
| `GET` | `/api/sectores/{id}/jefes` | Jefes de un sector |

No cargar todos los usuarios en pantallas de alta si la base puede crecer. Implementar busqueda incremental por `nombre`, `apellido` o `legajo` cuando haya UI de administracion.

## Cliente API sugerido

Centralizar llamadas en un modulo dedicado, por ejemplo:

```text
src/features/solicitudes-horas-extras/api.ts
```

Ejemplo:

```ts
const BASE = "/api/solicitudes-horas-extras";

export async function listMisSolicitudes(params: Record<string, unknown>) {
  return apiFetchJson<SolicitudHoraExtraListItem[]>(
    `${BASE}/mis?${toQueryString(params)}`
  );
}

export async function createSolicitud(request: CreateSolicitudHoraExtraRequest) {
  return apiFetchJson<SolicitudHoraExtraDetails>(BASE, {
    method: "POST",
    body: JSON.stringify(request)
  });
}

export async function approveAsBoss(id: number) {
  return apiFetchNoContent(`${BASE}/jefe-sector/${id}/aprobar`, {
    method: "POST"
  });
}

export async function rejectAsBoss(id: number, motivo: string) {
  return apiFetchNoContent(`${BASE}/jefe-sector/${id}/rechazar`, {
    method: "POST",
    body: JSON.stringify({ motivo })
  });
}
```

`toQueryString` debe omitir valores `null`, `undefined` y strings vacios.

## Pantallas recomendadas

### Mis solicitudes

Ruta sugerida:

```text
/horas-extras/mis
```

Contenido:

- Tabla de solicitudes propias.
- Filtros por fecha desde/hasta, estado, tipo de compensacion y aprobaciones.
- Boton para nueva solicitud.
- Acciones por fila:
  - Ver detalle.
  - Editar solo si esta en `PendienteAprobacionJefeSector`, la aprobacion del jefe esta `Pendiente` y no hay `jefeSectorAprobadorId`.
  - Cancelar solo si esta en `PendienteAprobacionJefeSector` o `PendienteAprobacionRrhh`.

Columnas minimas:

- Fecha.
- Horario autorizado.
- Duracion.
- Tipo de compensacion.
- Estado general.
- Aprobacion jefe.
- Aprobacion RRHH.
- Fecha de solicitud.
- Acciones.

### Nueva solicitud

Ruta sugerida:

```text
/horas-extras/nueva
```

Campos:

- Fecha.
- Hora de entrada.
- Hora de salida.
- Tipo de compensacion.
- Descripcion de tareas.
- Observaciones.

Comportamiento:

- Calcular duracion estimada en frontend para feedback inmediato.
- Si `horaSalida <= horaEntrada`, mostrar que termina al dia siguiente.
- Al guardar, llamar `POST /api/solicitudes-horas-extras`.
- Al recibir `201`, redirigir al detalle propio o a "Mis solicitudes".

### Detalle de solicitud

Ruta sugerida:

```text
/horas-extras/mis/:id
```

Contenido:

- Datos principales de la solicitud.
- Estado general y estados de aprobacion.
- Informacion de jefe aprobador o motivo de rechazo.
- Informacion de RRHH aprobador o motivo de rechazo.
- Datos de cancelacion si corresponde.
- Datos de cumplimiento si corresponde.
- Historial en una pestana o seccion secundaria.

Para el historial se puede usar `details.historial` cuando viene en el detalle. Si se necesita refrescar solo historial, llamar `GET /api/solicitudes-horas-extras/{id}/historial`.

### Bandeja de jefe

Ruta sugerida:

```text
/horas-extras/jefe/pendientes
```

Mostrar solo a usuarios con rol `Jefe`.

Contenido:

- Tabla de solicitudes pendientes de aprobacion del jefe.
- Filtros por empleado, legajo, fecha, sector y tipo de compensacion.
- Acciones:
  - Ver detalle.
  - Aprobar.
  - Rechazar con motivo obligatorio.
  - Marcar como cumplida si la solicitud ya esta `Aprobada`.

Luego de aprobar o rechazar:

- Invalidar/refrescar la lista.
- Mostrar feedback.
- La aprobacion de jefe no significa autorizacion final; la solicitud pasa a RRHH.

### Bandeja RRHH

Ruta sugerida:

```text
/horas-extras/rrhh/pendientes
```

Mostrar solo a usuarios con rol `RecursosHumanos`.

Contenido:

- Tabla de solicitudes aprobadas por jefe y pendientes de RRHH.
- Filtros por empleado, legajo, sector, jefe aprobador, fecha, tipo de compensacion y fecha de aprobacion del jefe.
- Acciones:
  - Ver detalle.
  - Aprobar.
  - Rechazar con motivo obligatorio.

Luego de aprobar:

- La solicitud queda en `Aprobada`.
- Si luego se marca como cumplida y es compensatoria, impactara en banco de horas.
- Si es paga, quedara disponible para liquidacion cuando se cumpla.

### Cumplimiento

La accion "Marcar como cumplida" aplica a solicitudes en estado `Aprobada`.

Disponible en:

- Vista de jefe para empleados asignados.
- Vista de Recursos Humanos.
- Vista administrativa.

Formulario:

- Hora de entrada real, opcional.
- Hora de salida real, opcional.
- Comentario, opcional.

Reglas:

- Si se carga una hora real, se deben cargar ambas.
- Si no se cargan horas reales, el backend usa el horario autorizado.
- Si las horas reales difieren de las autorizadas, mostrar la diferencia de duracion antes de confirmar.
- Al confirmar, llamar al endpoint correspondiente segun el contexto.
- En RRHH, llamar a `POST /api/solicitudes-horas-extras/rrhh/{id}/cumplir`.

### Administracion

Ruta sugerida:

```text
/admin/horas-extras
```

Mostrar solo a usuarios con rol `Administrador`.

Contenido:

- Listado global con filtros administrativos.
- Crear solicitud en nombre de otro empleado.
- Resolver la aprobacion pendiente actual con `POST /api/solicitudes-horas-extras/admin/{id}/aprobar` o `POST /api/solicitudes-horas-extras/admin/{id}/rechazar`.
- Si la solicitud esta en `PendienteAprobacionJefeSector`, la decision administrativa resuelve la etapa de jefe.
- Si la solicitud esta en `PendienteAprobacionRrhh`, la decision administrativa resuelve la etapa de RRHH.
- Cancelar solicitudes pendientes, aprobadas o rechazadas.
- Marcar como cumplida una solicitud aprobada.

Importante: el contrato actual no tiene un endpoint `GET /api/solicitudes-horas-extras/admin/{id}` para detalle administrativo general. Para una pantalla de detalle admin completa, pedir o implementar ese endpoint en backend. Mientras no exista, la vista admin puede operar desde el listado y consultar historial con `GET /api/solicitudes-horas-extras/{id}/historial`.

### Historial global

Ruta sugerida:

```text
/horas-extras/historial
```

Mostrar a `Administrador` o `RecursosHumanos`.

Contenido:

- Filtros por empleado, usuario que realizo la accion, rango de fechas, accion, estado anterior y estado nuevo.
- Tabla cronologica descendente.
- Acceso a la solicitud si hay una ruta de detalle disponible para el rol.

## Reglas de negocio que debe reflejar la UI

- El empleado crea solicitudes para si mismo.
- El administrador puede crear solicitudes en nombre de otro empleado.
- La solicitud creada queda en `PendienteAprobacionJefeSector`.
- Nadie puede aprobar o rechazar su propia solicitud.
- El jefe aprueba primero; RRHH solo actua despues.
- Una solicitud se considera autorizada solo cuando tiene aprobacion de jefe y RRHH.
- Cada rechazo requiere motivo.
- El administrador puede resolver solicitudes propias o de otros usuarios en la etapa pendiente actual.
- No mostrar acciones de aprobar, rechazar, cancelar, cumplir ni liquidar sobre solicitudes `Cancelada`.
- El empleado solo puede modificar solicitudes pendientes sin actuacion del jefe.
- El empleado puede cancelar solicitudes pendientes de aprobacion.
- Si la solicitud ya tuvo una aprobacion o resolucion, la cancelacion requiere motivo.
- Una solicitud aprobada no se modifica; debe cancelarse y generarse una nueva.
- Solo una solicitud `Aprobada` puede marcarse como `Cumplida`.
- Las solicitudes rechazadas o canceladas no bloquean una nueva solicitud en el mismo horario.
- El backend rechaza superposiciones activas con `409`.
- La cantidad de minutos la calcula el backend. El calculo frontend es solo informativo.

## Validaciones frontend

Validar antes de enviar:

- `fecha` obligatoria.
- `horaEntrada` obligatoria.
- `horaSalida` obligatoria.
- `horaEntrada !== horaSalida`.
- `descripcionTareas.trim()` obligatoria.
- `tipoCompensacion` obligatorio.
- En rechazo, `motivo.trim()` obligatorio.
- En resolucion administrativa rechazada, `motivoRechazo.trim()` obligatorio.
- En cumplimiento, `horaEntradaReal` y `horaSalidaReal` deben enviarse juntas o ambas en `null`.

No duplicar toda la logica de autorizacion del backend. La UI debe evitar acciones invalidas, pero debe mostrar bien los errores devueltos por API.

## Manejo de errores

Errores controlados usan `ProblemDetails`:

```ts
type ProblemDetails = {
  status?: number;
  title?: string;
  detail?: string;
};
```

Estados esperados:

| Status | Causa | Manejo frontend |
| --- | --- | --- |
| `400` | Validacion de request | Mostrar `detail` junto al formulario o como alerta |
| `401` | Token faltante, invalido, expirado o acceso rechazado por servicio | Limpiar sesion si aplica y volver a login |
| `403` | Rol insuficiente en `[Authorize]` | Mostrar acceso denegado |
| `404` | Solicitud o usuario no encontrado | Mostrar recurso no disponible |
| `409` | Conflicto, superposicion o concurrencia | Mostrar `detail` y permitir corregir |
| `422` | Regla de negocio | Mostrar `detail` sin cerrar sesion |
| `500` | Error inesperado | Mensaje generico |

En acciones mutantes, deshabilitar el boton mientras el request esta pendiente para evitar dobles envios.

## Estados visuales

Usar badges consistentes:

| Estado | Label sugerido | Estilo sugerido |
| --- | --- | --- |
| `PendienteAprobacionJefeSector` | Pendiente jefe | Advertencia |
| `PendienteAprobacionRrhh` | Pendiente RRHH | Informativo |
| `Aprobada` | Aprobada | Exito |
| `Rechazada` | Rechazada | Error |
| `Cancelada` | Cancelada | Neutral |
| `Cumplida` | Cumplida | Exito destacado |

Para aprobaciones:

| Estado | Label sugerido |
| --- | --- |
| `Pendiente` | Pendiente |
| `Aprobada` | Aprobada |
| `Rechazada` | Rechazada |

## Calculo de duracion en frontend

Usar este calculo solo para vista previa:

```ts
export function calcularMinutos(horaEntrada: string, horaSalida: string) {
  const [eh, em] = horaEntrada.split(":").map(Number);
  const [sh, sm] = horaSalida.split(":").map(Number);
  const entrada = eh * 60 + em;
  let salida = sh * 60 + sm;

  if (salida <= entrada) {
    salida += 24 * 60;
  }

  return salida - entrada;
}

export function formatDuracion(minutos: number) {
  const h = Math.floor(minutos / 60);
  const m = minutos % 60;
  return `${h}h ${m}m`;
}
```

## Query keys y cache

Si se usa TanStack Query o similar, separar keys por contexto:

```ts
["solicitudes-horas-extras", "mis", filters]
["solicitudes-horas-extras", "mis", id]
["solicitudes-horas-extras", "jefe-pendientes", filters]
["solicitudes-horas-extras", "rrhh-pendientes", filters]
["solicitudes-horas-extras", "admin", filters]
["solicitudes-horas-extras", "historial", id]
["solicitudes-horas-extras", "historial-global", filters]
```

Luego de crear, editar, cancelar, aprobar, rechazar o cumplir:

- Invalidar la lista del contexto actual.
- Invalidar el detalle de la solicitud.
- Invalidar historial de la solicitud.
- Si la solicitud fue compensatoria y paso a `Cumplida`, invalidar tambien banco de horas cuando exista ese modulo en frontend.
- Si la solicitud fue paga y paso a `Cumplida`, invalidar liquidaciones cuando exista ese modulo en frontend.

## Componentes recomendados

Crear componentes reutilizables:

- `SolicitudHoraExtraForm`
- `SolicitudesHorasExtrasTable`
- `SolicitudHoraExtraStatusBadge`
- `AprobacionBadge`
- `SolicitudHoraExtraFilters`
- `SolicitudHoraExtraDetail`
- `HistorialSolicitudHoraExtraTimeline`
- `RejectSolicitudDialog`
- `CancelSolicitudDialog`
- `MarkFulfilledSolicitudDialog`
- `ResolveApprovalDialog`

Separar reglas de habilitacion de acciones en funciones puras:

```ts
export function canEditOwn(solicitud: SolicitudHoraExtraDetails | SolicitudHoraExtraListItem) {
  return solicitud.estado === EstadoSolicitudHoraExtra.PendienteAprobacionJefeSector &&
    solicitud.estadoAprobacionJefeSector === EstadoAprobacion.Pendiente &&
    !("jefeSectorAprobadorId" in solicitud && solicitud.jefeSectorAprobadorId);
}

export function canCancelOwn(solicitud: SolicitudHoraExtraListItem) {
  return solicitud.estado === EstadoSolicitudHoraExtra.PendienteAprobacionJefeSector ||
    solicitud.estado === EstadoSolicitudHoraExtra.PendienteAprobacionRrhh;
}

export function canMarkFulfilled(solicitud: SolicitudHoraExtraListItem) {
  return solicitud.estado === EstadoSolicitudHoraExtra.Aprobada &&
    solicitud.estadoAprobacionJefeSector === EstadoAprobacion.Aprobada &&
    solicitud.estadoAprobacionRrhh === EstadoAprobacion.Aprobada;
}
```

## UX minima esperada

- Mostrar skeleton o estado de carga en tablas y detalle.
- Mostrar estado vacio con accion principal cuando no hay solicitudes.
- Mantener filtros en query string para poder compartir o refrescar la vista.
- Confirmar acciones destructivas o irreversibles: cancelar, rechazar y marcar como cumplida.
- En modales de rechazo y cancelacion, enfocar automaticamente el campo de motivo.
- En formularios, preservar datos si el backend devuelve error corregible.
- Mostrar fechas y horas en formato local consistente.
- No mostrar acciones que el usuario no puede ejecutar por rol o estado.

## Testing sugerido

Pruebas unitarias:

- Mapeo de labels de enums.
- Calculo de duracion, incluyendo salida al dia siguiente.
- Validaciones de formulario.
- Funciones `canEditOwn`, `canCancelOwn`, `canMarkFulfilled`.
- Construccion de query string sin valores vacios.

Pruebas de integracion o e2e:

- Crear solicitud propia.
- Editar solicitud pendiente.
- Cancelar solicitud pendiente.
- Aprobar como jefe y verificar que desaparece de pendientes de jefe.
- Aprobar como RRHH y verificar estado `Aprobada`.
- Rechazar con motivo obligatorio.
- Marcar como cumplida con horario autorizado.
- Marcar como cumplida con horario real diferente.
- Intentar crear solicitud superpuesta y mostrar error `409`.
- Verificar limpieza de sesion ante `401`.

## Pendientes de contrato backend

Antes de cerrar el frontend completo, alinear estos puntos:

- No existe endpoint de detalle administrativo general `GET /api/solicitudes-horas-extras/admin/{id}`.
- No hay paginacion en listados; el frontend debe estar preparado para respuestas completas o pedir paginacion si el volumen sera alto.
- Los enums se exponen como numeros; si se prefiere string en frontend, agregar `JsonStringEnumConverter` en backend y actualizar este documento.
- `POST /api/solicitudes-horas-extras/admin` devuelve el detalle creado, pero el `Location` generado apunta al detalle propio. Usar el body de respuesta como fuente confiable hasta ajustar backend.
- No existe una bandeja RRHH especifica para listar solicitudes `Aprobada` pendientes de cumplimiento. Si RRHH debe gestionarlas de forma diferida, agregar un endpoint de listado o filtro para ese estado.

## Checklist de implementacion

- Crear tipos, constantes de enums y labels.
- Crear cliente API del modulo.
- Crear helpers de fecha, hora, duracion y query string.
- Implementar rutas protegidas por rol.
- Implementar "Mis solicitudes".
- Implementar formulario de alta y edicion.
- Implementar detalle con historial.
- Implementar bandeja de jefe.
- Implementar bandeja RRHH.
- Implementar vista administrativa.
- Implementar historial global para RRHH/admin.
- Agregar manejo uniforme de `ProblemDetails`.
- Agregar pruebas de reglas y helpers.
- Verificar contra Swagger con API local.
