# Auditoría - instrucciones para frontend

## Objetivo

Este documento define las instrucciones para desarrollar el módulo frontend de auditoría usando el contrato actual del backend.

Debe cubrir:

- Consulta de registros de auditoría con filtros.
- Detalle de registro individual.
- Auditoría de una entidad específica.
- Exportación de registros.

Para autenticación, manejo de sesión y roles base, usar `08_AUTH_FRONTEND.md`.

## Base API

Todas las rutas del módulo cuelgan de:

```text
/api/auditoria
```

## Reglas generales de integración

Todos los endpoints requieren:

```http
Authorization: Bearer {token}
```

Los DTOs C# usan PascalCase, pero ASP.NET Core serializa en camelCase. Los ejemplos usan camelCase.

## Fechas y enums

### DateTime

Los campos `fechaHoraUtc` se almacenan en UTC. Convertir a zona local solo en presentación.

El filtro acepta `fechaDesdeUtc` y `fechaHastaUtc` como `DateTime`. Enviar en formato ISO 8601:

```text
2026-07-01T00:00:00Z
```

## Roles y permisos

Roles disponibles:

- `Administrador`: acceso completo a todos los registros de auditoría.
- `RecursosHumanos`: acceso a registros relacionados con liquidaciones, banco de horas y solicitudes procesadas por RRHH.

Reglas de navegación:

- `Administrador` accede a rutas `/admin`.
- `RecursosHumanos` y `Administrador` acceden a rutas `/rrhh`.
- El backend filtra automáticamente el alcance de datos según el rol.
- No mostrar acciones de auditoría a usuarios sin rol `RecursosHumanos` o `Administrador`.

## Tipos TypeScript sugeridos

```ts
export type AuditoriaListItem = {
  id: number;
  usuarioId?: number | null;
  usuarioNombreUsuario?: string | null;
  accion: string;
  entidad: string;
  entidadId?: number | null;
  fechaHoraUtc: string;
  resultado: string;
  direccionIp?: string | null;
};

export type AuditoriaDetails = {
  id: number;
  usuarioId?: number | null;
  usuarioNombreUsuario?: string | null;
  accion: string;
  entidad: string;
  entidadId?: number | null;
  datosAnteriores?: string | null;
  datosNuevos?: string | null;
  fechaHoraUtc: string;
  direccionIp?: string | null;
  userAgent?: string | null;
  resultado: string;
  detalleError?: string | null;
};

export type AuditoriaFilter = {
  usuarioId?: number | null;
  accion?: string | null;
  entidad?: string | null;
  entidadId?: number | null;
  fechaDesdeUtc?: string | null;
  fechaHastaUtc?: string | null;
  resultado?: string | null;
  direccionIp?: string | null;
  limite?: number | null;
  pagina?: number | null;
  tamanoPagina?: number | null;
};

export type AuditoriaPagination = {
  pagina?: number | null;
  tamanoPagina?: number | null;
  limite?: number | null;
};

export type ProblemDetails = {
  status?: number;
  title?: string;
  detail?: string;
};
```

## Endpoints por rol

### Administrador

| Método | Ruta | Uso |
| --- | --- | --- |
| `GET` | `/api/auditoria/admin` | Listar registros con filtros |
| `GET` | `/api/auditoria/admin/{id}` | Detalle de registro |
| `GET` | `/api/auditoria/admin/entidades/{entidad}/{entidadId}` | Auditoría de entidad específica |
| `GET` | `/api/auditoria/admin/exportar` | Exportar registros |

Filtros de `GET /admin`:

- `usuarioId`
- `accion`
- `entidad`
- `entidadId`
- `fechaDesdeUtc`
- `fechaHastaUtc`
- `resultado`
- `direccionIp`
- `limite`
- `pagina`
- `tamanoPagina`

Ejemplo:

```http
GET /api/auditoria/admin?entidad=SolicitudHoraExtra&fechaDesdeUtc=2026-07-01T00:00:00Z&pagina=2&tamanoPagina=100
```

Paginacion:

- `pagina` es base 1. Si no se envia, el backend usa `1`.
- `tamanoPagina` define la cantidad de registros por pagina.
- `limite` sigue aceptado por compatibilidad y funciona como tamano de pagina si no se envia `tamanoPagina`.
- El backend limita el tamano maximo de pagina a `1000` registros.
- La respuesta sigue siendo un array de registros; no incluye metadata de total, pagina actual ni cantidad total.

Los endpoints de auditoria de entidad especifica tambien aceptan paginacion:

```http
GET /api/auditoria/admin/entidades/SolicitudHoraExtra/45?pagina=1&tamanoPagina=50
```

### Recursos Humanos y Administrador

| Método | Ruta | Uso |
| --- | --- | --- |
| `GET` | `/api/auditoria/rrhh` | Listar registros con filtros (alcance limitado) |
| `GET` | `/api/auditoria/rrhh/{id}` | Detalle de registro |
| `GET` | `/api/auditoria/rrhh/entidades/{entidad}/{entidadId}` | Auditoría de entidad específica |
| `GET` | `/api/auditoria/rrhh/exportar` | Exportar registros |

Los filtros y formato son iguales que `/admin`, pero el backend filtra automáticamente el alcance de datos permitido para RRHH.

## Respuestas principales

### List item

```json
{
  "id": 1523,
  "usuarioId": 5,
  "usuarioNombreUsuario": "lopez.maria",
  "accion": "Aprobar solicitud hora extra",
  "entidad": "SolicitudHoraExtra",
  "entidadId": 45,
  "fechaHoraUtc": "2026-07-15T12:30:00Z",
  "resultado": "Exitoso",
  "direccionIp": "192.168.1.100"
}
```

### Details

```json
{
  "id": 1523,
  "usuarioId": 5,
  "usuarioNombreUsuario": "lopez.maria",
  "accion": "Aprobar solicitud hora extra",
  "entidad": "SolicitudHoraExtra",
  "entidadId": 45,
  "datosAnteriores": "{\"Estado\":1}",
  "datosNuevos": "{\"Estado\":2,\"FechaAprobacion\":\"2026-07-15T12:30:00Z\"}",
  "fechaHoraUtc": "2026-07-15T12:30:00Z",
  "direccionIp": "192.168.1.100",
  "userAgent": "Mozilla/5.0...",
  "resultado": "Exitoso",
  "detalleError": null
}
```

## Exportación

Los endpoints `/exportar` devuelven un archivo CSV:

```http
GET /api/auditoria/admin/exportar?entidad=LiquidacionHoraExtra&fechaDesdeUtc=2026-07-01T00:00:00Z
```

Respuesta:

- `Content-Type: text/csv; charset=utf-8`
- `Content-Disposition: attachment; filename="auditoria_YYYYMMDD_HHmmss.csv"`

La UI debe descargar el archivo directamente.

La exportacion no usa `pagina` ni `tamanoPagina`; para controlar el maximo de registros exportados usar `limite`.

## Cliente API sugerido

```ts
const BASE = "/api/auditoria";

export async function listAuditoriaAdmin(params: AuditoriaFilter) {
  return apiFetchJson<AuditoriaListItem[]>(
    `${BASE}/admin?${toQueryString(params)}`
  );
}

export async function getAuditoriaByIdAdmin(id: number) {
  return apiFetchJson<AuditoriaDetails>(`${BASE}/admin/${id}`);
}

export async function listAuditoriaByEntityAdmin(
  entidad: string,
  entidadId: number,
  params?: AuditoriaPagination
) {
  return apiFetchJson<AuditoriaListItem[]>(
    `${BASE}/admin/entidades/${encodeURIComponent(entidad)}/${entidadId}?${toQueryString(params ?? {})}`
  );
}

export async function exportAuditoriaAdmin(params: AuditoriaFilter) {
  return apiFetchFile(`${BASE}/admin/exportar?${toQueryString(params)}`);
}

export async function listAuditoriaRrhh(params: AuditoriaFilter) {
  return apiFetchJson<AuditoriaListItem[]>(
    `${BASE}/rrhh?${toQueryString(params)}`
  );
}

export async function getAuditoriaByIdRrhh(id: number) {
  return apiFetchJson<AuditoriaDetails>(`${BASE}/rrhh/${id}`);
}

export async function listAuditoriaByEntityRrhh(
  entidad: string,
  entidadId: number,
  params?: AuditoriaPagination
) {
  return apiFetchJson<AuditoriaListItem[]>(
    `${BASE}/rrhh/entidades/${encodeURIComponent(entidad)}/${entidadId}?${toQueryString(params ?? {})}`
  );
}

export async function exportAuditoriaRrhh(params: AuditoriaFilter) {
  return apiFetchFile(`${BASE}/rrhh/exportar?${toQueryString(params)}`);
}
```

## Rutas frontend sugeridas

### Auditoría - Administrador

```text
/auditoria/admin
```

Mostrar solo a usuarios con rol `Administrador`.

Mostrar:

- Filtros por usuario, acción, entidad, entidad ID, fecha desde/hasta, resultado y dirección IP.
- Controles de paginacion con `pagina` y `tamanoPagina`.
- Tabla con usuario, acción, entidad, entidad ID, fecha/hora (local), resultado y dirección IP.
- Acción de ver detalle.
- Botón de exportar que llama a `GET /admin/exportar` con los filtros activos.

### Auditoría - Recursos Humanos

```text
/auditoria/rrhh
```

Mostrar a usuarios con rol `RecursosHumanos` o `Administrador`.

Mostrar:

- Misma estructura que `/admin` pero llamando a endpoints `/rrhh`.
- El backend filtra automáticamente el alcance permitido.

### Detalle de registro

```text
/auditoria/admin/:id
/auditoria/rrhh/:id
```

Mostrar:

- Datos básicos: usuario, acción, entidad, entidad ID, fecha/hora (local), resultado.
- Datos anteriores y nuevos (JSON formateado si existe).
- Información técnica: dirección IP, user agent, detalle de error.
- Enlace a la entidad afectada si corresponde y existe pantalla para ella.

### Auditoría de entidad

Integrar en pantallas de detalle de otras entidades. Por ejemplo:

- En detalle de solicitud de hora extra: mostrar botón "Ver auditoría" que llame a `GET /entidades/SolicitudHoraExtra/{id}`.
- En detalle de liquidación: enlace a `GET /entidades/LiquidacionHoraExtra/{id}`.

Mostrar lista de eventos relacionados con esa entidad específica con controles de paginacion.

## Valores de filtro comunes

Entidades principales:

- `Usuario`
- `SolicitudHoraExtra`
- `BancoHorasCompensatorias`
- `SolicitudUsoHorasCompensatorias`
- `LiquidacionHoraExtra`
- `Notificacion`

Acciones comunes:

- `Inicio de sesión exitoso`
- `Inicio de sesión fallido`
- `Crear solicitud`
- `Aprobar solicitud`
- `Rechazar solicitud`
- `Cancelar solicitud`
- `Procesar liquidación`
- `Anular liquidación`
- `Generar crédito`
- `Generar débito`

Resultados:

- `Exitoso`
- `Fallido`

Implementar estos como opciones predefinidas en los filtros, pero permitir entrada manual para valores no listados.

## Formato de fechas

Convertir `fechaHoraUtc` a zona local en presentación:

```ts
export function formatUtcToLocal(utcString: string) {
  return new Date(utcString).toLocaleString("es-AR", {
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
    hour: "2-digit",
    minute: "2-digit",
    second: "2-digit"
  });
}
```

Para filtros, permitir seleccionar fecha/hora local y convertir a UTC antes de enviar:

```ts
export function toUtcString(localDateString: string) {
  return new Date(localDateString).toISOString();
}
```

## Visualización de datos JSON

Los campos `datosAnteriores` y `datosNuevos` contienen JSON como string. En el detalle:

- Parsear el JSON y mostrarlo formateado.
- Si el parsing falla, mostrar el string crudo.
- Resaltar diferencias entre datos anteriores y nuevos si ambos existen.

```ts
export function formatJsonData(jsonString?: string | null) {
  if (!jsonString) return null;
  try {
    return JSON.stringify(JSON.parse(jsonString), null, 2);
  } catch {
    return jsonString;
  }
}
```

## Manejo de errores

| Status | Causa | UI sugerida |
| --- | --- | --- |
| `401` | Token faltante o expirado | Limpiar sesión y redirigir a login |
| `403` | Usuario sin rol suficiente | Mostrar acceso denegado |
| `404` | Registro no encontrado | Mostrar mensaje y volver al listado |

## Cache e invalidación

Query keys sugeridas:

```ts
["auditoria", "admin", filters]
["auditoria", "admin", id]
["auditoria", "admin", "entidad", entidad, entidadId, pagination]
["auditoria", "rrhh", filters]
["auditoria", "rrhh", id]
["auditoria", "rrhh", "entidad", entidad, entidadId, pagination]
```

Los registros de auditoría son inmutables. No requieren invalidación tras acciones mutantes en otros módulos. Usar cache con tiempos de validación largos.

## Validaciones

- No enviar filtros vacíos en query string.
- Validar que `fechaDesdeUtc` sea anterior a `fechaHastaUtc` si ambos están presentes.
- `limite` debe ser un número positivo si se especifica.
- `pagina` debe ser un número positivo si se especifica.
- `tamanoPagina` debe ser un número positivo si se especifica.
- Si se envian `tamanoPagina` y `limite`, `tamanoPagina` tiene prioridad para listados.

## Checklist de implementación

- Definir tipos TypeScript.
- Crear cliente API del módulo.
- Implementar rutas protegidas por rol.
- Implementar pantalla de listado con filtros para administrador.
- Implementar pantalla de listado con filtros para RRHH.
- Implementar paginacion en listados generales y en auditoria de entidad.
- Implementar detalle de registro.
- Implementar exportación a CSV.
- Integrar enlace a auditoría de entidad desde pantallas de detalle de otros módulos.
- Formatear fechas UTC a zona local en presentación.
- Parsear y formatear JSON en datos anteriores y nuevos.
- Cubrir errores `401`, `403` y `404`.

## Limitaciones del contrato actual

- Los listados de auditoria tienen paginacion por `pagina` y `tamanoPagina`, pero no devuelven metadata de total.
- No existe endpoint para borrar registros de auditoría (por diseño).
- El alcance de datos para RRHH está definido en backend; la UI no puede predecir qué registros estarán disponibles sin consultar.
- La exportación devuelve CSV estático, no Excel ni otros formatos.
