# Uso de horas compensatorias - instrucciones para frontend

## Objetivo

Este documento define las instrucciones para desarrollar el modulo frontend de solicitudes de uso de horas compensatorias usando el contrato actual del backend.

Debe cubrir:

- Alta, listado, cancelacion y consulta de solicitudes propias.
- Bandeja de aprobacion para jefe de sector.
- Aprobacion, rechazo y marca de uso por jefe de sector.
- Gestion de solicitudes por Recursos Humanos y administradores.
- Creacion de solicitudes para empleados desde gestion.
- Consulta del debito de banco de horas asociado a una solicitud aprobada.
- Integracion visual con el banco de horas compensatorias.

Para autenticacion, manejo de sesion y roles base, usar tambien `08_AUTH_FRONTEND.md`.

Para saldo y movimientos de banco de horas, usar tambien `10_BANCO_HORAS_FRONTEND.md`.

## Base API

En desarrollo, la API puede correr en:

- `http://localhost:5026`
- `https://localhost:7117`

Swagger esta disponible en ambiente `Development` en:

- `http://localhost:5026/swagger`
- `https://localhost:7117/swagger`

Todas las rutas del modulo cuelgan de:

```text
/api/solicitudes-uso-horas-compensatorias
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
"horaDesde": "09:00:00",
"horaHasta": "13:00:00"
```

Si el input HTML devuelve `HH:mm`, normalizar agregando `:00` antes de enviar.

El backend permite rangos que cruzan medianoche: si `horaHasta` es menor o igual que `horaDesde`, calcula la duracion sumando un dia al horario de fin. La UI debe mostrar esta situacion de forma explicita antes de guardar.

### DateTime

Los campos `fechaSolicitud`, `fechaResolucion`, `fechaCancelacion`, `fechaHora` y `fechaMovimiento` llegan como DateTime. Mostrarlos en zona local solo en la capa de presentacion.

### Enums

El backend actual no configura `JsonStringEnumConverter`, por lo que el frontend debe enviar y esperar enums como numeros.

```ts
export const EstadoSolicitudUsoHorasCompensatorias = {
  Pendiente: 1,
  Aprobada: 2,
  Rechazada: 3,
  Cancelada: 4,
  Utilizada: 5
} as const;

export const AccionHistorialSolicitudUsoHorasCompensatorias = {
  Creada: 1,
  Aprobada: 2,
  Rechazada: 3,
  CanceladaPorEmpleado: 4,
  CanceladaPorAdministrador: 5,
  CanceladaPorRecursosHumanos: 6,
  MarcadaComoUtilizada: 7,
  DebitoGenerado: 8,
  ReversionGenerada: 9
} as const;

export const TipoMovimientoBancoHoras = {
  Credito: 1,
  Debito: 2,
  AjustePositivo: 3,
  AjusteNegativo: 4,
  Reversion: 5
} as const;
```

Crear mapas de labels en frontend, no mostrar numeros crudos en UI.

Labels sugeridos:

| Enum | Valor | Label |
| --- | --- | --- |
| `EstadoSolicitudUsoHorasCompensatorias` | `1` | Pendiente |
| `EstadoSolicitudUsoHorasCompensatorias` | `2` | Aprobada |
| `EstadoSolicitudUsoHorasCompensatorias` | `3` | Rechazada |
| `EstadoSolicitudUsoHorasCompensatorias` | `4` | Cancelada |
| `EstadoSolicitudUsoHorasCompensatorias` | `5` | Utilizada |
| `AccionHistorialSolicitudUsoHorasCompensatorias` | `1` | Creada |
| `AccionHistorialSolicitudUsoHorasCompensatorias` | `2` | Aprobada |
| `AccionHistorialSolicitudUsoHorasCompensatorias` | `3` | Rechazada |
| `AccionHistorialSolicitudUsoHorasCompensatorias` | `4` | Cancelada por empleado |
| `AccionHistorialSolicitudUsoHorasCompensatorias` | `5` | Cancelada por administrador |
| `AccionHistorialSolicitudUsoHorasCompensatorias` | `6` | Cancelada por RRHH |
| `AccionHistorialSolicitudUsoHorasCompensatorias` | `7` | Marcada como utilizada |
| `AccionHistorialSolicitudUsoHorasCompensatorias` | `8` | Debito generado |
| `AccionHistorialSolicitudUsoHorasCompensatorias` | `9` | Reversion generada |
| `TipoMovimientoBancoHoras` | `2` | Debito |
| `TipoMovimientoBancoHoras` | `5` | Reversion |

## Roles y permisos de UI

Roles disponibles:

- `Empleado`
- `Jefe`
- `RecursosHumanos`
- `Administrador`

Reglas de navegacion:

- Cualquier usuario autenticado puede usar "Mis usos de horas".
- `Jefe` puede acceder a la bandeja de solicitudes pendientes de sus empleados asignados.
- `Jefe` puede aprobar, rechazar y marcar como utilizada una solicitud visible para el.
- `RecursosHumanos` puede acceder a gestion de solicitudes de uso de horas compensatorias.
- `Administrador` puede acceder a las mismas rutas de gestion que `RecursosHumanos`.
- La UI no debe mostrar acciones de aprobacion, rechazo, cancelacion administrativa ni consulta de movimiento a usuarios sin rol suficiente.

No usar solo permisos de UI como seguridad. El backend sigue siendo la autoridad.

## Reglas de negocio visibles en frontend

- Una solicitud siempre nace en estado `Pendiente`.
- El empleado solo puede cancelar solicitudes propias en estado `Pendiente`.
- Jefe, RRHH o Administrador no pueden aprobar ni rechazar su propia solicitud.
- El jefe solo puede operar solicitudes de empleados que tenga asignados como jefe activo.
- Solo se pueden aprobar solicitudes en estado `Pendiente`.
- Al aprobar, el backend valida que el empleado tenga saldo suficiente en banco de horas.
- Al aprobar, el backend genera automaticamente un movimiento `Debito` en banco de horas.
- Solo una solicitud `Aprobada` puede marcarse como `Utilizada`.
- Una solicitud solo puede marcarse como `Utilizada` desde la fecha solicitada.
- RRHH o Administrador pueden cancelar solicitudes `Pendiente` o `Aprobada`.
- Si RRHH o Administrador cancelan una solicitud `Aprobada`, el backend genera una `Reversion` del debito.
- El motivo es obligatorio para crear, rechazar y cancelar desde gestion.
- El motivo de cancelacion propia del empleado es opcional segun el contrato actual.

La UI debe validar lo basico antes de enviar, pero debe mostrar los errores del backend como fuente definitiva.

## Tipos TypeScript sugeridos

```ts
type EstadoSolicitudUsoHorasCompensatoriasValue = 1 | 2 | 3 | 4 | 5;
type AccionHistorialSolicitudUsoHorasCompensatoriasValue =
  | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9;
type TipoMovimientoBancoHorasValue = 1 | 2 | 3 | 4 | 5;

export type CreateSolicitudUsoHorasCompensatoriasRequest = {
  fecha: string;
  horaDesde: string;
  horaHasta: string;
  motivo: string;
  observacionesEmpleado?: string | null;
};

export type CreateSolicitudUsoHorasCompensatoriasAdminRequest =
  CreateSolicitudUsoHorasCompensatoriasRequest & {
    empleadoId: number;
  };

export type RechazarSolicitudUsoHorasCompensatoriasRequest = {
  motivo: string;
};

export type CancelSolicitudUsoHorasCompensatoriasRequest = {
  motivo?: string | null;
};

export type SolicitudUsoHorasCompensatoriasListItem = {
  id: number;
  empleadoId: number;
  empleado: string;
  legajo: string;
  sectorId: number;
  sector: string;
  fecha: string;
  horaDesde: string;
  horaHasta: string;
  cantidadMinutos: number;
  motivo: string;
  estado: EstadoSolicitudUsoHorasCompensatoriasValue;
  fechaSolicitud: string;
  jefeResponsableId?: number | null;
};

export type SolicitudUsoHorasCompensatoriasDetails =
  SolicitudUsoHorasCompensatoriasListItem & {
    jefeResponsable?: string | null;
    observacionesEmpleado?: string | null;
    fechaResolucion?: string | null;
    resueltoPorUsuarioId?: number | null;
    resueltoPorUsuario?: string | null;
    motivoRechazo?: string | null;
    fechaCancelacion?: string | null;
    canceladoPorUsuarioId?: number | null;
    canceladoPorUsuario?: string | null;
    motivoCancelacion?: string | null;
    movimientoBancoHorasId?: number | null;
    movimientoBancoHoras?: BancoMovimientoUsoHorasCompensatorias | null;
    historial: HistorialSolicitudUsoHorasCompensatorias[];
  };

export type HistorialSolicitudUsoHorasCompensatorias = {
  id: number;
  solicitudUsoHorasCompensatoriasId: number;
  estadoAnterior?: EstadoSolicitudUsoHorasCompensatoriasValue | null;
  estadoNuevo: EstadoSolicitudUsoHorasCompensatoriasValue;
  accion: AccionHistorialSolicitudUsoHorasCompensatoriasValue;
  realizadoPorUsuarioId: number;
  realizadoPorUsuario: string;
  fechaHora: string;
  comentario?: string | null;
};

export type BancoMovimientoUsoHorasCompensatorias = {
  id: number;
  empleadoId: number;
  tipoMovimiento: TipoMovimientoBancoHorasValue;
  cantidadMinutos: number;
  impactoSaldoMinutos: number;
  fechaMovimiento: string;
  motivo: string;
  anulado: boolean;
  movimientoRelacionadoId?: number | null;
};

export type ProblemDetails = {
  status?: number;
  title?: string;
  detail?: string;
};
```

## Endpoints separados por rol

### Empleado

Todo usuario autenticado puede crear, listar, consultar y cancelar sus propias solicitudes.

| Metodo | Ruta | Rol | Uso |
| --- | --- | --- | --- |
| `POST` | `/api/solicitudes-uso-horas-compensatorias` | Autenticado | Crear solicitud propia |
| `GET` | `/api/solicitudes-uso-horas-compensatorias/mis` | Autenticado | Listar solicitudes propias |
| `GET` | `/api/solicitudes-uso-horas-compensatorias/mis/{id}` | Autenticado, duenio de la solicitud | Consultar detalle propio |
| `POST` | `/api/solicitudes-uso-horas-compensatorias/mis/{id}/cancelar` | Autenticado, duenio de la solicitud | Cancelar solicitud propia pendiente |

Filtros de `GET /mis`:

- `fechaDesde`
- `fechaHasta`
- `estado`

Ejemplo:

```http
GET /api/solicitudes-uso-horas-compensatorias/mis?fechaDesde=2026-07-01&fechaHasta=2026-07-31&estado=1
```

### Jefe de sector

`Jefe` puede operar solicitudes pendientes de empleados que tenga asignados.

| Metodo | Ruta | Rol | Uso |
| --- | --- | --- | --- |
| `GET` | `/api/solicitudes-uso-horas-compensatorias/jefe-sector/pendientes` | `Jefe` | Listar pendientes del jefe |
| `POST` | `/api/solicitudes-uso-horas-compensatorias/jefe-sector/{id}/aprobar` | `Jefe` | Aprobar como jefe |
| `POST` | `/api/solicitudes-uso-horas-compensatorias/jefe-sector/{id}/rechazar` | `Jefe` | Rechazar como jefe |
| `POST` | `/api/solicitudes-uso-horas-compensatorias/jefe-sector/{id}/utilizar` | `Jefe` | Marcar como utilizada |

Filtros de `GET /jefe-sector/pendientes`:

- `empleadoId`
- `legajo`
- `sectorId`
- `fecha`

Ejemplo:

```http
GET /api/solicitudes-uso-horas-compensatorias/jefe-sector/pendientes?sectorId=3&fecha=2026-07-18
```

Importante: el contrato actual no tiene endpoint de detalle para jefe, por ejemplo `GET /api/solicitudes-uso-horas-compensatorias/jefe-sector/{id}`. Para una pantalla de revision del jefe, usar los datos del listado. Si se necesita historial o detalle completo antes de aprobar/rechazar, pedir o implementar ese endpoint en backend.

### Recursos Humanos

`RecursosHumanos` puede listar todas las solicitudes, crear solicitudes para empleados, consultar detalle, aprobar, rechazar, cancelar y consultar el movimiento de banco asociado.

| Metodo | Ruta | Rol | Uso |
| --- | --- | --- | --- |
| `GET` | `/api/solicitudes-uso-horas-compensatorias/rrhh` | `RecursosHumanos` | Listar solicitudes para gestion |
| `POST` | `/api/solicitudes-uso-horas-compensatorias/rrhh` | `RecursosHumanos` | Crear solicitud para un empleado |
| `GET` | `/api/solicitudes-uso-horas-compensatorias/rrhh/{id}` | `RecursosHumanos` | Consultar detalle para gestion |
| `POST` | `/api/solicitudes-uso-horas-compensatorias/rrhh/{id}/aprobar` | `RecursosHumanos` | Aprobar desde gestion |
| `POST` | `/api/solicitudes-uso-horas-compensatorias/rrhh/{id}/rechazar` | `RecursosHumanos` | Rechazar desde gestion |
| `POST` | `/api/solicitudes-uso-horas-compensatorias/rrhh/{id}/cancelar` | `RecursosHumanos` | Cancelar desde gestion |
| `GET` | `/api/solicitudes-uso-horas-compensatorias/rrhh/{id}/movimiento` | `RecursosHumanos` | Consultar debito/reversion asociado |

Filtros de `GET /rrhh`:

- `empleadoId`
- `legajo`
- `sectorId`
- `fechaDesde`
- `fechaHasta`
- `estado`

Ejemplo:

```http
GET /api/solicitudes-uso-horas-compensatorias/rrhh?sectorId=3&fechaDesde=2026-07-01&fechaHasta=2026-07-31&estado=2
```

Reglas especificas:

- Mostrar saldo disponible del empleado antes de aprobar si la UI tiene ese dato desde `GET /api/banco-horas/rrhh/empleado/saldo`.
- Si no se consulta saldo antes, igual permitir la accion y mostrar el error del backend si no hay saldo suficiente.
- Al aprobar, invalidar caches de solicitudes y banco de horas del empleado.
- Al cancelar una solicitud aprobada, invalidar tambien el movimiento y saldo porque se genera una reversion.

### Administrador

El contrato actual usa las mismas rutas `/rrhh` para `Administrador`. El atributo `[Authorize]` permite `Administrador` o `RecursosHumanos`.

| Metodo | Ruta | Rol | Uso |
| --- | --- | --- | --- |
| `GET` | `/api/solicitudes-uso-horas-compensatorias/rrhh` | `Administrador` | Listar solicitudes para gestion |
| `POST` | `/api/solicitudes-uso-horas-compensatorias/rrhh` | `Administrador` | Crear solicitud para un empleado |
| `GET` | `/api/solicitudes-uso-horas-compensatorias/rrhh/{id}` | `Administrador` | Consultar detalle para gestion |
| `POST` | `/api/solicitudes-uso-horas-compensatorias/rrhh/{id}/aprobar` | `Administrador` | Aprobar desde gestion |
| `POST` | `/api/solicitudes-uso-horas-compensatorias/rrhh/{id}/rechazar` | `Administrador` | Rechazar desde gestion |
| `POST` | `/api/solicitudes-uso-horas-compensatorias/rrhh/{id}/cancelar` | `Administrador` | Cancelar desde gestion |
| `GET` | `/api/solicitudes-uso-horas-compensatorias/rrhh/{id}/movimiento` | `Administrador` | Consultar debito/reversion asociado |

Reglas especificas:

- Mostrar confirmacion antes de aprobar o cancelar una solicitud aprobada, porque impacta el banco de horas.
- Para rechazos y cancelaciones administrativas, exigir un motivo no vacio antes de enviar.
- Aunque `Administrador` pueda operar gestion, no mostrar estas acciones si el usuario solo tiene rol `Empleado` o `Jefe`.

## Payloads de requests

### Crear solicitud propia

```http
POST /api/solicitudes-uso-horas-compensatorias
```

```json
{
  "fecha": "2026-07-18",
  "horaDesde": "09:00:00",
  "horaHasta": "13:00:00",
  "motivo": "Uso de horas compensatorias por tramite personal",
  "observacionesEmpleado": "Saldo acordado con mi jefe directo"
}
```

Respuesta esperada:

- `201 Created`
- Body: `SolicitudUsoHorasCompensatoriasDetails`

### Crear solicitud para empleado

```http
POST /api/solicitudes-uso-horas-compensatorias/rrhh
```

```json
{
  "empleadoId": 12,
  "fecha": "2026-07-18",
  "horaDesde": "09:00:00",
  "horaHasta": "13:00:00",
  "motivo": "Uso de horas compensatorias cargado por RRHH",
  "observacionesEmpleado": "Carga solicitada por el empleado"
}
```

Respuesta esperada:

- `201 Created`
- Body: `SolicitudUsoHorasCompensatoriasDetails`

### Rechazar como jefe o gestion

```http
POST /api/solicitudes-uso-horas-compensatorias/jefe-sector/{id}/rechazar
POST /api/solicitudes-uso-horas-compensatorias/rrhh/{id}/rechazar
```

```json
{
  "motivo": "El sector no tiene cobertura suficiente para esa fecha"
}
```

Respuesta esperada:

- `204 No Content`

### Cancelar solicitud propia

```http
POST /api/solicitudes-uso-horas-compensatorias/mis/{id}/cancelar
```

```json
{
  "motivo": "Ya no necesito usar las horas ese dia"
}
```

Respuesta esperada:

- `204 No Content`

El `motivo` puede enviarse como `null` o omitirse si la UI decide permitir cancelacion sin comentario.

### Cancelar desde gestion

```http
POST /api/solicitudes-uso-horas-compensatorias/rrhh/{id}/cancelar
```

```json
{
  "motivo": "Cancelacion administrativa por reprogramacion del sector"
}
```

Respuesta esperada:

- `204 No Content`

Si la solicitud estaba `Aprobada`, el backend genera una reversion del debito en banco de horas.

### Aprobar

```http
POST /api/solicitudes-uso-horas-compensatorias/jefe-sector/{id}/aprobar
POST /api/solicitudes-uso-horas-compensatorias/rrhh/{id}/aprobar
```

No requiere body.

Respuesta esperada:

- `204 No Content`

Al aprobar, el backend genera un movimiento `Debito` en banco de horas.

### Marcar como utilizada

```http
POST /api/solicitudes-uso-horas-compensatorias/jefe-sector/{id}/utilizar
```

No requiere body.

Respuesta esperada:

- `204 No Content`

Solo aplica para rol `Jefe` en el contrato actual.

## Respuestas principales

### List item

```json
{
  "id": 24,
  "empleadoId": 12,
  "empleado": "Perez, Ana",
  "legajo": "EMP-0012",
  "sectorId": 3,
  "sector": "Administracion",
  "fecha": "2026-07-18",
  "horaDesde": "09:00:00",
  "horaHasta": "13:00:00",
  "cantidadMinutos": 240,
  "motivo": "Uso de horas compensatorias por tramite personal",
  "estado": 1,
  "fechaSolicitud": "2026-07-15T14:30:00",
  "jefeResponsableId": null
}
```

### Detail

```json
{
  "id": 24,
  "empleadoId": 12,
  "empleado": "Perez, Ana",
  "legajo": "EMP-0012",
  "sectorId": 3,
  "sector": "Administracion",
  "jefeResponsableId": 7,
  "jefeResponsable": "Gomez, Laura",
  "fecha": "2026-07-18",
  "horaDesde": "09:00:00",
  "horaHasta": "13:00:00",
  "cantidadMinutos": 240,
  "motivo": "Uso de horas compensatorias por tramite personal",
  "observacionesEmpleado": "Saldo acordado con mi jefe directo",
  "estado": 2,
  "fechaSolicitud": "2026-07-15T14:30:00",
  "fechaResolucion": "2026-07-15T15:10:00",
  "resueltoPorUsuarioId": 7,
  "resueltoPorUsuario": "Gomez, Laura",
  "motivoRechazo": null,
  "fechaCancelacion": null,
  "canceladoPorUsuarioId": null,
  "canceladoPorUsuario": null,
  "motivoCancelacion": null,
  "movimientoBancoHorasId": 90,
  "movimientoBancoHoras": {
    "id": 90,
    "empleadoId": 12,
    "tipoMovimiento": 2,
    "cantidadMinutos": 240,
    "impactoSaldoMinutos": -240,
    "fechaMovimiento": "2026-07-15T15:10:00",
    "motivo": "Debito por uso aprobado de horas compensatorias.",
    "anulado": false,
    "movimientoRelacionadoId": null
  },
  "historial": [
    {
      "id": 101,
      "solicitudUsoHorasCompensatoriasId": 24,
      "estadoAnterior": null,
      "estadoNuevo": 1,
      "accion": 1,
      "realizadoPorUsuarioId": 12,
      "realizadoPorUsuario": "Perez, Ana",
      "fechaHora": "2026-07-15T14:30:00",
      "comentario": "Solicitud creada."
    }
  ]
}
```

## Endpoints auxiliares utiles

Para filtros y selects:

| Metodo | Ruta | Uso |
| --- | --- | --- |
| `GET` | `/api/banco-horas/mis/saldo` | Mostrar saldo propio antes de pedir uso |
| `GET` | `/api/banco-horas/rrhh/empleado/saldo` | Mostrar saldo de empleado en gestion |
| `GET` | `/api/sectores?activo=true` | Select de sectores activos |
| `GET` | `/api/usuarios?activo=true` | Buscar empleados |
| `GET` | `/api/usuarios/{id}/empleados` | Empleados asociados a un jefe |
| `GET` | `/api/sectores/{id}/empleados` | Empleados de un sector |

No cargar todos los usuarios en pantallas de alta si la base puede crecer. Implementar busqueda incremental por `nombre`, `apellido` o `legajo` cuando haya UI de gestion.

## Cliente API sugerido

Centralizar llamadas en un modulo dedicado, por ejemplo:

```text
src/features/uso-horas-compensatorias/api.ts
```

Ejemplo:

```ts
const BASE = "/api/solicitudes-uso-horas-compensatorias";

export async function listMisSolicitudes(params: Record<string, unknown>) {
  return apiFetchJson<SolicitudUsoHorasCompensatoriasListItem[]>(
    `${BASE}/mis?${toQueryString(params)}`
  );
}

export async function createSolicitud(
  request: CreateSolicitudUsoHorasCompensatoriasRequest
) {
  return apiFetchJson<SolicitudUsoHorasCompensatoriasDetails>(BASE, {
    method: "POST",
    body: JSON.stringify(request)
  });
}

export async function cancelMine(id: number, motivo?: string | null) {
  return apiFetchNoContent(`${BASE}/mis/${id}/cancelar`, {
    method: "POST",
    body: JSON.stringify({ motivo })
  });
}

export async function listPendientesJefe(params: Record<string, unknown>) {
  return apiFetchJson<SolicitudUsoHorasCompensatoriasListItem[]>(
    `${BASE}/jefe-sector/pendientes?${toQueryString(params)}`
  );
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

export async function markAsUsed(id: number) {
  return apiFetchNoContent(`${BASE}/jefe-sector/${id}/utilizar`, {
    method: "POST"
  });
}

export async function listGestion(params: Record<string, unknown>) {
  return apiFetchJson<SolicitudUsoHorasCompensatoriasListItem[]>(
    `${BASE}/rrhh?${toQueryString(params)}`
  );
}

export async function getGestionById(id: number) {
  return apiFetchJson<SolicitudUsoHorasCompensatoriasDetails>(
    `${BASE}/rrhh/${id}`
  );
}

export async function createForEmployee(
  request: CreateSolicitudUsoHorasCompensatoriasAdminRequest
) {
  return apiFetchJson<SolicitudUsoHorasCompensatoriasDetails>(`${BASE}/rrhh`, {
    method: "POST",
    body: JSON.stringify(request)
  });
}

export async function approveAsManagement(id: number) {
  return apiFetchNoContent(`${BASE}/rrhh/${id}/aprobar`, {
    method: "POST"
  });
}

export async function rejectAsManagement(id: number, motivo: string) {
  return apiFetchNoContent(`${BASE}/rrhh/${id}/rechazar`, {
    method: "POST",
    body: JSON.stringify({ motivo })
  });
}

export async function cancelAsManagement(id: number, motivo: string) {
  return apiFetchNoContent(`${BASE}/rrhh/${id}/cancelar`, {
    method: "POST",
    body: JSON.stringify({ motivo })
  });
}

export async function getMovimiento(id: number) {
  return apiFetchJson<BancoMovimientoUsoHorasCompensatorias>(
    `${BASE}/rrhh/${id}/movimiento`
  );
}
```

## Rutas frontend sugeridas

### Mis usos de horas

```text
/horas-compensatorias/uso/mis
```

Mostrar:

- Filtros por fecha desde, fecha hasta y estado.
- Tabla con fecha, rango horario, duracion, motivo, estado y fecha de solicitud.
- Accion de detalle.
- Accion de cancelar solo si `estado === Pendiente`.

### Nuevo uso de horas

```text
/horas-compensatorias/uso/nuevo
```

Flujo:

- Consultar saldo propio con `GET /api/banco-horas/mis/saldo`.
- Mostrar saldo disponible en horas y minutos.
- Permitir seleccionar fecha, hora desde, hora hasta, motivo y observaciones.
- Calcular duracion estimada en minutos antes de enviar.
- Si la duracion supera el saldo mostrado, advertir al usuario antes de guardar.
- Al guardar, llamar `POST /api/solicitudes-uso-horas-compensatorias`.
- Al crear correctamente, invalidar `mis solicitudes de uso` y redirigir al detalle propio.

### Detalle propio

```text
/horas-compensatorias/uso/mis/:id
```

Llamar:

```http
GET /api/solicitudes-uso-horas-compensatorias/mis/{id}
```

Mostrar:

- Datos generales de la solicitud.
- Estado actual.
- Resolucion, rechazo o cancelacion si existen.
- Movimiento de banco asociado si existe en el detalle.
- Historial.
- Accion de cancelar solo si la solicitud esta `Pendiente`.

### Bandeja de jefe

```text
/horas-compensatorias/uso/jefe/pendientes
```

Mostrar solo a usuarios con rol `Jefe`.

Llamar:

```http
GET /api/solicitudes-uso-horas-compensatorias/jefe-sector/pendientes
```

Mostrar:

- Filtros por empleado, legajo, sector y fecha.
- Lista de solicitudes pendientes.
- Acciones de aprobar y rechazar.
- Accion de marcar como utilizada solo cuando la solicitud ya fue aprobada no aparece en esta bandeja porque el endpoint lista solo pendientes. Para gestionar utilizadas, se necesita una vista basada en otro endpoint o extender el backend.

Nota: como no existe detalle de jefe, cualquier modal de aprobacion debe usar los datos disponibles en el listado. Para ver historial antes de decidir, se requiere un endpoint backend nuevo.

### Gestion RRHH/Admin

```text
/horas-compensatorias/uso/gestion
```

Mostrar solo a usuarios con rol `RecursosHumanos` o `Administrador`.

Llamar:

```http
GET /api/solicitudes-uso-horas-compensatorias/rrhh
```

Mostrar:

- Filtros por empleado, legajo, sector, fecha desde, fecha hasta y estado.
- Tabla con empleado, legajo, sector, fecha, duracion, estado y fecha de solicitud.
- Acciones segun estado: aprobar, rechazar, cancelar, ver detalle y ver movimiento.
- Boton para crear solicitud para un empleado.

### Nuevo uso desde gestion

```text
/horas-compensatorias/uso/gestion/nuevo
```

Mostrar solo a `RecursosHumanos` o `Administrador`.

Flujo:

- Buscar empleado por nombre, apellido o legajo.
- Consultar saldo del empleado con `GET /api/banco-horas/rrhh/empleado/saldo`.
- Permitir fecha, hora desde, hora hasta, motivo y observaciones.
- Calcular duracion y advertir si supera el saldo mostrado.
- Enviar `POST /api/solicitudes-uso-horas-compensatorias/rrhh`.

### Detalle de gestion

```text
/horas-compensatorias/uso/gestion/:id
```

Llamar:

```http
GET /api/solicitudes-uso-horas-compensatorias/rrhh/{id}
```

Mostrar:

- Datos completos de solicitud.
- Datos de resolucion, rechazo o cancelacion.
- Movimiento de banco de horas asociado.
- Historial.
- Acciones administrativas segun estado.

## Estados y acciones de UI

| Estado | Acciones empleado | Acciones jefe | Acciones RRHH/Admin |
| --- | --- | --- | --- |
| `Pendiente` | Cancelar | Aprobar, rechazar | Aprobar, rechazar, cancelar |
| `Aprobada` | Ver | Marcar como utilizada | Cancelar, ver movimiento |
| `Rechazada` | Ver | Ver en historico si existe endpoint | Ver detalle |
| `Cancelada` | Ver | Ver en historico si existe endpoint | Ver detalle, ver movimiento si aplica |
| `Utilizada` | Ver | Ver | Ver detalle, ver movimiento |

El contrato actual no expone un listado historico para jefe ni un listado especifico de aprobadas pendientes de utilizar. Si esa operacion es necesaria para el jefe, pedir o implementar un endpoint nuevo.

## Formato de duraciones

El backend envia `cantidadMinutos` como entero. La UI debe formatear:

```ts
export function formatMinutes(totalMinutes: number) {
  const sign = totalMinutes < 0 ? "-" : "";
  const abs = Math.abs(totalMinutes);
  const hours = Math.floor(abs / 60);
  const minutes = abs % 60;
  return `${sign}${hours}h ${minutes.toString().padStart(2, "0")}m`;
}
```

Usar este formato para:

- Saldo disponible.
- Duracion solicitada.
- Impacto de movimientos de banco de horas.

## Query strings

No enviar parametros vacios, `null`, `undefined` o strings en blanco. Construir query strings con una utilidad comun:

```ts
export function toQueryString(params: Record<string, unknown>) {
  const search = new URLSearchParams();

  for (const [key, value] of Object.entries(params)) {
    if (value === undefined || value === null || value === "") {
      continue;
    }

    search.set(key, String(value));
  }

  return search.toString();
}
```

## Manejo de errores

Errores controlados usan `ProblemDetails`:

```json
{
  "status": 400,
  "title": "Validation error",
  "detail": "Debe indicar el motivo de uso de horas compensatorias."
}
```

Casos esperados:

| Status | Causa habitual | UI sugerida |
| --- | --- | --- |
| `400` | Validacion de input o motivo faltante | Mostrar `detail` cerca del formulario |
| `401` | Token faltante, invalido o expirado | Limpiar sesion y redirigir a login |
| `403` | Usuario sin rol suficiente | Mostrar acceso denegado |
| `404` | Solicitud o empleado inexistente | Mostrar mensaje y volver al listado |
| `409` | Conflicto de negocio, por ejemplo debito ya generado | Mostrar `detail` y refrescar datos |

Errores generados directamente por `[Authorize]`, como token faltante, token invalido o rol insuficiente, pueden devolver `401` o `403` sin este body.

## Cache e invalidacion

Query keys sugeridas:

```ts
["uso-horas-compensatorias", "mis", filters]
["uso-horas-compensatorias", "mis", id]
["uso-horas-compensatorias", "jefe-pendientes", filters]
["uso-horas-compensatorias", "gestion", filters]
["uso-horas-compensatorias", "gestion", id]
["uso-horas-compensatorias", "movimiento", id]
["banco-horas", "mis-saldo"]
["banco-horas", "rrhh-empleado-saldo", empleadoIdOrLegajo]
```

Invalidar:

- Al crear: listados propios o de gestion segun corresponda.
- Al cancelar: listado afectado, detalle afectado y saldo si la solicitud estaba aprobada.
- Al aprobar: listado afectado, detalle afectado, movimiento y saldo de banco de horas.
- Al rechazar: listado afectado y detalle afectado.
- Al marcar como utilizada: listado afectado y detalle afectado.

## Integracion con banco de horas

El uso de horas compensatorias impacta el banco de horas al aprobar, no al crear.

Reglas visuales:

- Antes de crear, mostrar saldo disponible cuando sea posible.
- En solicitudes `Pendiente`, mostrar el impacto potencial como negativo.
- En solicitudes `Aprobada` o `Utilizada`, mostrar el debito real asociado.
- En solicitudes `Cancelada` que estuvieron aprobadas, mostrar la reversion cuando el detalle o el endpoint de movimiento la exponga.
- Si `movimientoBancoHoras` viene `null`, no inventar estado de banco. Mostrar solo que no hay movimiento asociado.

## Validaciones de formulario

Validar en frontend:

- `fecha` obligatoria.
- `horaDesde` obligatoria.
- `horaHasta` obligatoria.
- `horaDesde` y `horaHasta` no pueden ser iguales.
- `motivo` obligatorio para crear y rechazar.
- `motivo` obligatorio para cancelar desde gestion.
- `empleadoId` obligatorio al crear desde gestion.
- `observacionesEmpleado` opcional.

No bloquear la carga por saldo insuficiente solo con validacion local, salvo que el producto lo defina asi. El saldo pudo cambiar desde la ultima consulta; el backend debe decidir.

## Checklist de implementacion

- Implementar cliente API del modulo.
- Definir tipos TypeScript y mapas de labels para enums.
- Implementar rutas protegidas por rol.
- Implementar pantalla de solicitudes propias.
- Implementar formulario de nueva solicitud propia con saldo visible.
- Implementar detalle propio con historial.
- Implementar cancelacion propia.
- Implementar bandeja de jefe.
- Implementar aprobar y rechazar como jefe.
- Implementar marca como utilizada si existe una pantalla que liste solicitudes aprobadas.
- Implementar gestion RRHH/Admin.
- Implementar alta desde gestion.
- Implementar detalle de gestion.
- Implementar aprobacion, rechazo y cancelacion desde gestion.
- Implementar consulta de movimiento asociado.
- Invalidar cache de banco de horas cuando una accion impacte saldos.
- Cubrir errores `400`, `401`, `403`, `404` y `409`.

## Limitaciones del contrato actual

- No existe endpoint de detalle para jefe: `GET /api/solicitudes-uso-horas-compensatorias/jefe-sector/{id}`.
- No existe endpoint de historial separado para solicitudes de uso de horas compensatorias.
- No existe listado especifico para jefe de solicitudes `Aprobada` pendientes de marcar como `Utilizada`.
- `POST /api/solicitudes-uso-horas-compensatorias/jefe-sector/{id}/utilizar` existe, pero la unica bandeja de jefe lista solo `Pendiente`; la UI necesita otra fuente para encontrar solicitudes aprobadas.
- La gestion RRHH y Administrador comparten rutas `/rrhh`; no hay rutas `/admin` especificas en el contrato actual.
- El endpoint `GET /api/solicitudes-uso-horas-compensatorias/rrhh/{id}/movimiento` devuelve `404` si la solicitud no tiene movimiento asociado.
