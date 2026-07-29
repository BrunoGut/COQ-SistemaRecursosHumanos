# Liquidación de horas extras - instrucciones para frontend

## Objetivo

Este documento define las instrucciones para desarrollar el módulo frontend de liquidación de horas extras usando el contrato actual del backend.

Debe cubrir:

- Consulta de liquidaciones propias por parte del empleado.
- Listado de solicitudes pendientes de liquidación para Recursos Humanos y administradores.
- Creación, procesamiento individual y procesamiento por lote de liquidaciones.
- Consulta, detalle y anulación de liquidaciones desde gestión.
- Exportación de liquidaciones por período.
- Integración visual con solicitudes de horas extras.

Para autenticación, manejo de sesión y roles base, usar también `08_AUTH_FRONTEND.md`.

Para contexto sobre solicitudes de horas extras, consultar `09_SOLICITUDES_HORAS_EXTRAS_FRONTEND.md`.

## Base API

En desarrollo, la API puede correr en:

- `http://localhost:5026`
- `https://localhost:7117`

Swagger está disponible en ambiente `Development` en:

- `http://localhost:5026/swagger`
- `https://localhost:7117/swagger`

Todas las rutas del módulo cuelgan de:

```text
/api/liquidaciones-horas-extras
```

El backend tiene CORS configurado para:

```text
http://localhost:5173
```

## Reglas generales de integración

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
"fechaCumplimientoDesde": "2026-07-01"
```

No construir estas fechas con `Date.toISOString()` si vienen de un input local, porque puede cambiar el día por zona horaria.

### DateTime

Los campos `fechaProcesamiento`, `fechaCreacion`, `fechaAnulacion` y `fechaCumplimiento` llegan como DateTime. Mostrarlos en zona local solo en la capa de presentación.

### Periodo

El campo `periodo` es un string libre que representa el período de liquidación (por ejemplo `"2026-07"`). La UI debe permitir seleccionarlo o escribirlo, y validar que tenga formato consistente antes de enviar. No enviar vacío ni solo espacios.

### Enums

El backend actual no configura `JsonStringEnumConverter`, por lo que el frontend debe enviar y esperar enums como números.

```ts
export const EstadoLiquidacionHoraExtra = {
  Pendiente: 1,
  Procesada: 2,
  Anulada: 3
} as const;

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
```

Crear mapas de labels en frontend, no mostrar números crudos en UI.

Labels sugeridos:

| Enum | Valor | Label |
| --- | --- | --- |
| `EstadoLiquidacionHoraExtra` | `1` | Pendiente |
| `EstadoLiquidacionHoraExtra` | `2` | Procesada |
| `EstadoLiquidacionHoraExtra` | `3` | Anulada |
| `TipoCompensacionHoraExtra` | `1` | Paga |
| `TipoCompensacionHoraExtra` | `2` | Compensatoria |
| `EstadoSolicitudHoraExtra` | `1` | Pendiente aprobación jefe |
| `EstadoSolicitudHoraExtra` | `2` | Pendiente aprobación RRHH |
| `EstadoSolicitudHoraExtra` | `3` | Aprobada |
| `EstadoSolicitudHoraExtra` | `4` | Rechazada |
| `EstadoSolicitudHoraExtra` | `5` | Cancelada |
| `EstadoSolicitudHoraExtra` | `6` | Cumplida |

## Roles y permisos de UI

Roles disponibles:

- `Empleado`
- `Jefe`
- `RecursosHumanos`
- `Administrador`

Reglas de navegación:

- Cualquier usuario autenticado puede consultar "Mis liquidaciones".
- `RecursosHumanos` puede acceder a la bandeja de solicitudes pendientes de liquidar, crear liquidaciones, procesarlas, consultarlas y anularlas.
- `Administrador` puede acceder a las mismas rutas de gestión que `RecursosHumanos`.
- `Jefe` no tiene endpoints propios en el contrato actual de liquidaciones. No mostrar acciones de gestión a usuarios con solo rol `Jefe`.
- La UI no debe mostrar acciones de creación, procesamiento, anulación ni exportación a usuarios sin rol suficiente.

No usar solo permisos de UI como seguridad. El backend sigue siendo la autoridad.

## Reglas de negocio visibles en frontend

- Solo las solicitudes de tipo `Paga` y en estado `Cumplida` pueden liquidarse.
- Una solicitud no puede tener más de una liquidación activa.
- Una liquidación nace en estado `Pendiente`.
- Para que una liquidación sea pagada, debe procesarse (estado `Procesada`).
- Una liquidación `Procesada` no se modifica. Para corregirla, debe anularse y crearse una nueva.
- La anulación siempre requiere un motivo no vacío.
- Un empleado no puede procesar su propia liquidación (validado en backend).
- Al crear, el campo `cantidadMinutos` se toma de `minutosALiquidar` de la solicitud pendiente: minutos reales si existen, o autorizados si no.
- El procesamiento por lote aplica el mismo `periodo` y `observaciones` a todas las solicitudes seleccionadas.

La UI debe validar lo básico antes de enviar, pero debe mostrar los errores del backend como fuente definitiva.

## Tipos TypeScript sugeridos

```ts
type EstadoLiquidacionHoraExtraValue = 1 | 2 | 3;
type TipoCompensacionHoraExtraValue = 1 | 2;
type EstadoSolicitudHoraExtraValue = 1 | 2 | 3 | 4 | 5 | 6;

export type SolicitudPendienteLiquidacion = {
  solicitudHoraExtraId: number;
  empleadoId: number;
  empleado: string;
  legajo: string;
  sectorId: number;
  sector: string;
  fecha: string;
  fechaCumplimiento?: string | null;
  cantidadMinutos: number;
  cantidadMinutosReal?: number | null;
  minutosALiquidar: number;
  jefeResponsableId?: number | null;
  jefeResponsable?: string | null;
};

export type LiquidacionHoraExtraListItem = {
  id: number;
  solicitudHoraExtraId: number;
  empleadoId: number;
  empleado: string;
  legajo: string;
  sectorId: number;
  sector: string;
  periodo: string;
  cantidadMinutos: number;
  estado: EstadoLiquidacionHoraExtraValue;
  fechaProcesamiento?: string | null;
  procesadoPorUsuarioId?: number | null;
  procesadoPorUsuario?: string | null;
};

export type LiquidacionSolicitudHoraExtra = {
  id: number;
  fecha: string;
  horaEntrada: string;
  horaSalida: string;
  cantidadMinutos: number;
  horaEntradaReal?: string | null;
  horaSalidaReal?: string | null;
  cantidadMinutosReal?: number | null;
  tipoCompensacion: TipoCompensacionHoraExtraValue;
  estado: EstadoSolicitudHoraExtraValue;
  fechaCumplimiento?: string | null;
};

export type LiquidacionHoraExtraDetails = LiquidacionHoraExtraListItem & {
  observaciones?: string | null;
  fechaCreacion: string;
  creadoPorUsuarioId: number;
  creadoPorUsuario: string;
  fechaAnulacion?: string | null;
  anuladoPorUsuarioId?: number | null;
  anuladoPorUsuario?: string | null;
  motivoAnulacion?: string | null;
  solicitud: LiquidacionSolicitudHoraExtra;
};

export type CreateLiquidacionHoraExtraRequest = {
  solicitudHoraExtraId: number;
  periodo: string;
  observaciones?: string | null;
};

export type ProcesarLiquidacionHoraExtraRequest = {
  periodo: string;
  observaciones?: string | null;
};

export type ProcesarLiquidacionesLoteRequest = {
  solicitudHoraExtraIds: number[];
  periodo: string;
  observaciones?: string | null;
};

export type AnularLiquidacionHoraExtraRequest = {
  motivo: string;
};

export type ProblemDetails = {
  status?: number;
  title?: string;
  detail?: string;
};
```

## Endpoints separados por rol

### Empleado

Todo usuario autenticado puede consultar sus propias liquidaciones.

| Método | Ruta | Rol | Uso |
| --- | --- | --- | --- |
| `GET` | `/api/liquidaciones-horas-extras/mis` | Autenticado | Listar mis liquidaciones |

Filtros de `GET /mis`:

- `periodo`
- `estado`

Ejemplo:

```http
GET /api/liquidaciones-horas-extras/mis?periodo=2026-07&estado=2
```

### Recursos Humanos y Administrador

`RecursosHumanos` y `Administrador` comparten las mismas rutas `/rrhh`.

| Método | Ruta | Rol | Uso |
| --- | --- | --- | --- |
| `GET` | `/api/liquidaciones-horas-extras/rrhh/solicitudes-pendientes` | `RecursosHumanos`, `Administrador` | Listar solicitudes pendientes de liquidar |
| `POST` | `/api/liquidaciones-horas-extras/rrhh` | `RecursosHumanos`, `Administrador` | Crear liquidación individual |
| `POST` | `/api/liquidaciones-horas-extras/rrhh/{id}/procesar` | `RecursosHumanos`, `Administrador` | Procesar una liquidación |
| `POST` | `/api/liquidaciones-horas-extras/rrhh/procesar-lote` | `RecursosHumanos`, `Administrador` | Procesar varias liquidaciones |
| `GET` | `/api/liquidaciones-horas-extras/rrhh` | `RecursosHumanos`, `Administrador` | Listar liquidaciones para gestión |
| `GET` | `/api/liquidaciones-horas-extras/rrhh/exportar` | `RecursosHumanos`, `Administrador` | Exportar liquidaciones por período |
| `GET` | `/api/liquidaciones-horas-extras/rrhh/{id}` | `RecursosHumanos`, `Administrador` | Consultar detalle de una liquidación |
| `POST` | `/api/liquidaciones-horas-extras/rrhh/{id}/anular` | `RecursosHumanos`, `Administrador` | Anular una liquidación |

Filtros de `GET /rrhh/solicitudes-pendientes`:

- `empleadoId`
- `legajo`
- `sectorId`
- `periodo`
- `fechaCumplimientoDesde`
- `fechaCumplimientoHasta`
- `jefeResponsableId`

Ejemplo:

```http
GET /api/liquidaciones-horas-extras/rrhh/solicitudes-pendientes?sectorId=3&periodo=2026-07
```

Filtros de `GET /rrhh`:

- `empleadoId`
- `legajo`
- `sectorId`
- `periodo`
- `estado`
- `fechaProcesamientoDesde`
- `fechaProcesamientoHasta`
- `procesadoPorUsuarioId`

Ejemplo:

```http
GET /api/liquidaciones-horas-extras/rrhh?sectorId=3&periodo=2026-07&estado=2
```

Filtros de `GET /rrhh/exportar`:

- `periodo` (requerido)
- `estado`

Ejemplo:

```http
GET /api/liquidaciones-horas-extras/rrhh/exportar?periodo=2026-07
```

## Payloads de requests

### Crear liquidación individual

```http
POST /api/liquidaciones-horas-extras/rrhh
```

```json
{
  "solicitudHoraExtraId": 45,
  "periodo": "2026-07",
  "observaciones": "Aprobado por RRHH en revisión de julio"
}
```

Respuesta esperada:

- `201 Created`
- Body: `LiquidacionHoraExtraDetails`

### Procesar una liquidación

```http
POST /api/liquidaciones-horas-extras/rrhh/{id}/procesar
```

```json
{
  "periodo": "2026-07",
  "observaciones": "Procesado en liquidación de julio"
}
```

Respuesta esperada:

- `200 OK`
- Body: `LiquidacionHoraExtraDetails`

### Procesar varias liquidaciones

```http
POST /api/liquidaciones-horas-extras/rrhh/procesar-lote
```

```json
{
  "solicitudHoraExtraIds": [45, 46, 47],
  "periodo": "2026-07",
  "observaciones": "Liquidación masiva de julio"
}
```

Respuesta esperada:

- `200 OK`
- Body: `LiquidacionHoraExtraDetails[]`

### Anular liquidación

```http
POST /api/liquidaciones-horas-extras/rrhh/{id}/anular
```

```json
{
  "motivo": "Error en los minutos registrados. Se generará una nueva liquidación corregida."
}
```

Respuesta esperada:

- `204 No Content`

## Respuestas principales

### Solicitud pendiente de liquidar

```json
{
  "solicitudHoraExtraId": 45,
  "empleadoId": 12,
  "empleado": "Perez, Ana",
  "legajo": "EMP-0012",
  "sectorId": 3,
  "sector": "Administración",
  "fecha": "2026-07-10",
  "fechaCumplimiento": "2026-07-10T18:30:00",
  "cantidadMinutos": 120,
  "cantidadMinutosReal": 135,
  "minutosALiquidar": 135,
  "jefeResponsableId": 7,
  "jefeResponsable": "Gomez, Laura"
}
```

### List item de liquidación

```json
{
  "id": 18,
  "solicitudHoraExtraId": 45,
  "empleadoId": 12,
  "empleado": "Perez, Ana",
  "legajo": "EMP-0012",
  "sectorId": 3,
  "sector": "Administración",
  "periodo": "2026-07",
  "cantidadMinutos": 135,
  "estado": 2,
  "fechaProcesamiento": "2026-07-21T10:00:00",
  "procesadoPorUsuarioId": 5,
  "procesadoPorUsuario": "Lopez, Maria"
}
```

### Detail de liquidación

```json
{
  "id": 18,
  "solicitudHoraExtraId": 45,
  "empleadoId": 12,
  "empleado": "Perez, Ana",
  "legajo": "EMP-0012",
  "sectorId": 3,
  "sector": "Administración",
  "periodo": "2026-07",
  "cantidadMinutos": 135,
  "estado": 2,
  "fechaProcesamiento": "2026-07-21T10:00:00",
  "procesadoPorUsuarioId": 5,
  "procesadoPorUsuario": "Lopez, Maria",
  "observaciones": "Procesado en liquidación de julio",
  "fechaCreacion": "2026-07-21T09:45:00",
  "creadoPorUsuarioId": 5,
  "creadoPorUsuario": "Lopez, Maria",
  "fechaAnulacion": null,
  "anuladoPorUsuarioId": null,
  "anuladoPorUsuario": null,
  "motivoAnulacion": null,
  "solicitud": {
    "id": 45,
    "fecha": "2026-07-10",
    "horaEntrada": "07:00:00",
    "horaSalida": "09:00:00",
    "cantidadMinutos": 120,
    "horaEntradaReal": "07:00:00",
    "horaSalidaReal": "09:15:00",
    "cantidadMinutosReal": 135,
    "tipoCompensacion": 1,
    "estado": 6,
    "fechaCumplimiento": "2026-07-10T18:30:00"
  }
}
```

## Endpoints auxiliares útiles

Para filtros y selects:

| Método | Ruta | Uso |
| --- | --- | --- |
| `GET` | `/api/sectores?activo=true` | Select de sectores activos |
| `GET` | `/api/usuarios?activo=true` | Buscar empleados |
| `GET` | `/api/sectores/{id}/empleados` | Empleados de un sector |

No cargar todos los usuarios en pantallas de gestión si la base puede crecer. Implementar búsqueda incremental por `nombre`, `apellido` o `legajo`.

## Cliente API sugerido

Centralizar llamadas en un módulo dedicado, por ejemplo:

```text
src/features/liquidaciones-horas-extras/api.ts
```

Ejemplo:

```ts
const BASE = "/api/liquidaciones-horas-extras";

export async function listMisLiquidaciones(params: Record<string, unknown>) {
  return apiFetchJson<LiquidacionHoraExtraListItem[]>(
    `${BASE}/mis?${toQueryString(params)}`
  );
}

export async function listSolicitudesPendientes(params: Record<string, unknown>) {
  return apiFetchJson<SolicitudPendienteLiquidacion[]>(
    `${BASE}/rrhh/solicitudes-pendientes?${toQueryString(params)}`
  );
}

export async function createLiquidacion(request: CreateLiquidacionHoraExtraRequest) {
  return apiFetchJson<LiquidacionHoraExtraDetails>(`${BASE}/rrhh`, {
    method: "POST",
    body: JSON.stringify(request)
  });
}

export async function procesarLiquidacion(id: number, request: ProcesarLiquidacionHoraExtraRequest) {
  return apiFetchJson<LiquidacionHoraExtraDetails>(`${BASE}/rrhh/${id}/procesar`, {
    method: "POST",
    body: JSON.stringify(request)
  });
}

export async function procesarLote(request: ProcesarLiquidacionesLoteRequest) {
  return apiFetchJson<LiquidacionHoraExtraDetails[]>(`${BASE}/rrhh/procesar-lote`, {
    method: "POST",
    body: JSON.stringify(request)
  });
}

export async function listLiquidaciones(params: Record<string, unknown>) {
  return apiFetchJson<LiquidacionHoraExtraListItem[]>(
    `${BASE}/rrhh?${toQueryString(params)}`
  );
}

export async function exportarLiquidaciones(params: Record<string, unknown>) {
  return apiFetchJson<LiquidacionHoraExtraListItem[]>(
    `${BASE}/rrhh/exportar?${toQueryString(params)}`
  );
}

export async function getLiquidacionById(id: number) {
  return apiFetchJson<LiquidacionHoraExtraDetails>(`${BASE}/rrhh/${id}`);
}

export async function anularLiquidacion(id: number, motivo: string) {
  return apiFetchNoContent(`${BASE}/rrhh/${id}/anular`, {
    method: "POST",
    body: JSON.stringify({ motivo })
  });
}
```

## Rutas frontend sugeridas

### Mis liquidaciones

```text
/horas-extras/liquidaciones/mis
```

Disponible para cualquier usuario autenticado.

Mostrar:

- Filtros por período y estado.
- Tabla con período, fecha de la solicitud, minutos liquidados, estado y fecha de procesamiento.
- Acción de ver detalle si la UI implementa una ruta propia para el empleado.

Nota: el contrato actual no expone `GET /mis/{id}`. El detalle solo está disponible para RRHH/Admin en `/rrhh/{id}`. Si el empleado necesita ver más información, extender el backend con un endpoint `GET /mis/{id}`.

### Bandeja de solicitudes pendientes de liquidar

```text
/horas-extras/liquidaciones/pendientes
```

Mostrar solo a usuarios con rol `RecursosHumanos` o `Administrador`.

Llamar:

```http
GET /api/liquidaciones-horas-extras/rrhh/solicitudes-pendientes
```

Mostrar:

- Filtros por empleado, legajo, sector, período, fecha de cumplimiento desde/hasta y jefe responsable.
- Tabla con empleado, legajo, sector, fecha, minutos autorizados, minutos reales, minutos a liquidar y jefe responsable.
- Acción de crear liquidación individual para cada fila.
- Selección múltiple para procesamiento por lote.
- Botón de procesar lote visible cuando hay al menos un elemento seleccionado.

### Gestión de liquidaciones

```text
/horas-extras/liquidaciones/gestion
```

Mostrar solo a usuarios con rol `RecursosHumanos` o `Administrador`.

Llamar:

```http
GET /api/liquidaciones-horas-extras/rrhh
```

Mostrar:

- Filtros por empleado, legajo, sector, período, estado, fecha de procesamiento desde/hasta y usuario que procesó.
- Tabla con empleado, legajo, sector, período, minutos, estado, fecha de procesamiento y procesado por.
- Acciones según estado: procesar (si `Pendiente`), ver detalle, anular (si `Pendiente` o `Procesada`).
- Botón de exportar que llama a `GET /rrhh/exportar` con el período activo en el filtro.

### Detalle de liquidación

```text
/horas-extras/liquidaciones/gestion/:id
```

Llamar:

```http
GET /api/liquidaciones-horas-extras/rrhh/{id}
```

Mostrar:

- Datos de la liquidación: período, minutos, estado, fecha de procesamiento y usuario que procesó.
- Datos de auditoría: creador, fecha de creación.
- Datos de anulación: usuario anulador, fecha y motivo si aplica.
- Datos de la solicitud de origen: fecha, rango horario, minutos autorizados, minutos reales, tipo de compensación y estado.
- Acciones según estado: procesar si `Pendiente`, anular si no está `Anulada`.

### Procesar liquidación individual

Puede implementarse como modal o página dentro del detalle.

Flujo:

- Mostrar datos actuales: empleado, período sugerido, minutos a liquidar.
- Pedir confirmación de período y observaciones opcionales.
- Llamar `POST /rrhh/{id}/procesar`.
- Al procesar correctamente, invalidar la lista de solicitudes pendientes, la lista de liquidaciones y el detalle afectado.

### Procesar por lote

Puede implementarse como modal o página de confirmación desde la bandeja de pendientes.

Flujo:

- Mostrar tabla resumen de las solicitudes seleccionadas con empleado, fecha y minutos.
- Pedir período (requerido) y observaciones opcionales, aplicados a todas.
- Advertir que el período afecta todas las solicitudes seleccionadas.
- Llamar `POST /rrhh/procesar-lote`.
- Al procesar correctamente, invalidar la lista de pendientes y la lista de liquidaciones.

### Anular liquidación

Implementar como modal de confirmación disponible desde el detalle o la lista.

Flujo:

- Mostrar datos resumidos de la liquidación a anular.
- Exigir un motivo no vacío.
- Llamar `POST /rrhh/{id}/anular`.
- Al anular, si la liquidación estaba `Procesada`, informar al usuario que deberá crear una nueva desde la bandeja de pendientes si quiere corregirla.
- Invalidar lista de liquidaciones y detalle afectado.

## Estados y acciones de UI

| Estado | Acciones empleado | Acciones RRHH/Admin |
| --- | --- | --- |
| `Pendiente` | Ver en listado | Procesar, anular, ver detalle |
| `Procesada` | Ver en listado | Anular, ver detalle |
| `Anulada` | Ver en listado | Ver detalle |

## Formato de duraciones

El backend envía `cantidadMinutos` y `minutosALiquidar` como enteros. La UI debe formatear:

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

- Minutos autorizados de la solicitud.
- Minutos reales de la solicitud.
- Minutos a liquidar.
- Minutos de la liquidación creada.

Cuando `cantidadMinutosReal` está presente, indicarlo visualmente como "real" y mostrar también el autorizado para comparación. Si no hay minutos reales, aclarar que se usó el valor autorizado.

## Query strings

No enviar parámetros vacíos, `null`, `undefined` o strings en blanco. Construir query strings con una utilidad común:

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
  "detail": "La solicitud ya tiene una liquidación activa."
}
```

Casos esperados:

| Status | Causa habitual | UI sugerida |
| --- | --- | --- |
| `400` | Validación de input, período vacío, liquidación duplicada | Mostrar `detail` cerca del formulario |
| `401` | Token faltante, inválido o expirado | Limpiar sesión y redirigir a login |
| `403` | Usuario sin rol suficiente o empleado procesando su propia liquidación | Mostrar acceso denegado |
| `404` | Liquidación o solicitud inexistente | Mostrar mensaje y volver al listado |
| `409` | Conflicto de negocio, por ejemplo liquidación ya procesada | Mostrar `detail` y refrescar datos |

Errores generados por `[Authorize]`, como token faltante o rol insuficiente, pueden devolver `401` o `403` sin body `ProblemDetails`.

En acciones mutantes (crear, procesar, anular), deshabilitar el botón mientras el request está pendiente para evitar dobles envíos.

## Cache e invalidación

Query keys sugeridas:

```ts
["liquidaciones-horas-extras", "mis", filters]
["liquidaciones-horas-extras", "solicitudes-pendientes", filters]
["liquidaciones-horas-extras", "gestion", filters]
["liquidaciones-horas-extras", "gestion", id]
["liquidaciones-horas-extras", "exportar", filters]
```

Invalidar:

- Al crear liquidación: lista de solicitudes pendientes y lista de gestión.
- Al procesar individual: lista de gestión y detalle afectado.
- Al procesar por lote: lista de solicitudes pendientes y lista de gestión.
- Al anular: lista de gestión y detalle afectado. Si la liquidación estaba `Procesada`, informar que la solicitud vuelve a aparecer en la bandeja de pendientes.

## Validaciones de formulario

Validar en frontend:

- `solicitudHoraExtraId` obligatorio al crear.
- `periodo` obligatorio al crear, procesar y exportar. No enviar vacío ni solo espacios.
- `motivo` obligatorio al anular. No aceptar textos vacíos ni solo espacios.
- `observaciones` opcional en todos los casos.
- En procesamiento por lote, validar que `solicitudHoraExtraIds` tenga al menos un elemento.

El backend es la autoridad sobre si una solicitud está disponible para liquidar. No bloquear el envío solo con validación local si la información pudo cambiar desde la última consulta.

## Exportación

El endpoint `GET /rrhh/exportar` devuelve la misma estructura que el listado de gestión (`LiquidacionHoraExtraListItem[]`). La UI puede:

- Descargar como CSV transformando la respuesta.
- Mostrar en pantalla con opción de copiar o imprimir.
- Pasar la respuesta a una librería de exportación existente en el proyecto.

El parámetro `periodo` es requerido. El parámetro `estado` es opcional para filtrar solo procesadas, pendientes o todas.

No implementar la exportación como descarga de archivo binario a menos que el backend agregue un endpoint específico. El contrato actual retorna JSON estándar.

## Integración con solicitudes de horas extras

La liquidación está asociada a una `SolicitudHoraExtra` de tipo `Paga` en estado `Cumplida`. El detalle de la liquidación incluye el objeto `solicitud` embebido. La UI puede:

- Mostrar un enlace a la solicitud de origen si la pantalla de solicitudes de horas extras existe y tiene una ruta de detalle.
- Mostrar el rango horario, los minutos autorizados y reales directamente desde el objeto embebido sin llamar a otro endpoint.

Si el módulo de solicitudes de horas extras tiene pantalla de detalle en:

```text
/horas-extras/solicitudes/:id
```

Linkear `solicitudHoraExtraId` a esa ruta desde el detalle de la liquidación.

## Checklist de implementación

- Definir tipos TypeScript y mapas de labels para enums.
- Crear cliente API del módulo.
- Implementar rutas protegidas por rol.
- Implementar pantalla de mis liquidaciones.
- Implementar bandeja de solicitudes pendientes de liquidar con filtros.
- Implementar creación de liquidación individual desde la bandeja.
- Implementar selección múltiple y procesamiento por lote desde la bandeja.
- Implementar pantalla de gestión de liquidaciones con filtros.
- Implementar detalle de liquidación con datos de solicitud embebidos.
- Implementar procesamiento individual desde el detalle.
- Implementar anulación con motivo obligatorio.
- Implementar exportación por período.
- Invalidar cache correctamente en cada acción mutante.
- Cubrir errores `400`, `401`, `403`, `404` y `409`.
- Deshabilitar acciones mientras el request está pendiente para evitar dobles envíos.
- No mostrar acciones de gestión a usuarios con solo rol `Empleado` o `Jefe`.

## Limitaciones del contrato actual

- No existe endpoint `GET /mis/{id}` para que el empleado consulte el detalle de una liquidación propia. El detalle completo solo está disponible para RRHH/Admin en `/rrhh/{id}`.
- No existe endpoint específico para `Jefe` dentro del módulo de liquidaciones.
- Las rutas de gestión están bajo `/rrhh`, aunque también las usa `Administrador`. No hay rutas `/admin` específicas en el contrato actual.
- El endpoint `GET /rrhh/exportar` devuelve JSON estándar, no un archivo binario. Si se requiere exportación en formato Excel o CSV desde el servidor, debe implementarse un endpoint adicional.
- Los listados no tienen paginación; el frontend debe estar preparado para respuestas completas o solicitar paginación si el volumen será alto.
- Los enums se exponen como números; si se prefiere string en frontend, agregar `JsonStringEnumConverter` en backend y actualizar este documento.
