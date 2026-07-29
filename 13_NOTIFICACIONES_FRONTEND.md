# Notificaciones - instrucciones para frontend

## Objetivo

Este documento define las instrucciones para desarrollar el módulo frontend de notificaciones internas usando el contrato actual del backend.

Debe cubrir:

- Consulta y listado de notificaciones propias del usuario autenticado.
- Conteo de notificaciones no leídas para mostrar en la UI global (campana).
- Marcado de notificaciones como leídas, individual y masivo.
- Archivado de notificaciones.
- Consulta de notificaciones archivadas.
- Integración visual con solicitudes de horas extras, solicitudes de uso de horas compensatorias, banco de horas, liquidaciones, usuarios y asignaciones de jefes.

Para autenticación, manejo de sesión y roles base, usar también `08_AUTH_FRONTEND.md`.

Las notificaciones son internas al sistema. No se envían correos electrónicos ni mensajes externos.

## Base API

En desarrollo, la API puede correr en:

- `http://localhost:5026`
- `https://localhost:7117`

Swagger está disponible en ambiente `Development` en:

- `http://localhost:5026/swagger`
- `https://localhost:7117/swagger`

Todas las rutas del módulo cuelgan de:

```text
/api/notificaciones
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

El token debe tratarse como opaco. No decodificarlo ni depender de su estructura interna.

Los DTOs C# usan PascalCase, pero ASP.NET Core serializa normalmente en camelCase. Los ejemplos de este documento usan camelCase.

## Fechas y enums

### DateOnly

Los filtros `fechaDesde` y `fechaHasta` se envían como `DateOnly` en formato:

```text
YYYY-MM-DD
```

Ejemplo:

```http
GET /api/notificaciones/mis?fechaDesde=2026-07-01&fechaHasta=2026-07-31
```

No construir estas fechas con `Date.toISOString()` si vienen de un input local, porque puede cambiar el día por zona horaria.

### DateTime

Los campos `fechaCreacion`, `fechaLectura` y `fechaArchivado` llegan como DateTime. Mostrarlos en zona local solo en la capa de presentación.

### Enums

El backend actual no configura `JsonStringEnumConverter`, por lo que el frontend debe enviar y esperar enums como números.

```ts
export const TipoNotificacion = {
  SolicitudHoraExtraCreada: 1,
  SolicitudHoraExtraAprobada: 2,
  SolicitudHoraExtraRechazada: 3,
  SolicitudHoraExtraCancelada: 4,
  SolicitudHoraExtraCumplida: 5,
  SolicitudUsoHorasCreada: 6,
  SolicitudUsoHorasAprobada: 7,
  SolicitudUsoHorasRechazada: 8,
  SolicitudUsoHorasCancelada: 9,
  MovimientoBancoHorasCreado: 10,
  MovimientoBancoHorasAnulado: 11,
  LiquidacionProcesada: 12,
  LiquidacionAnulada: 13,
  UsuarioModificado: 14,
  AsignacionJefeModificada: 15
} as const;
```

Crear mapas de labels en frontend, no mostrar números crudos en UI.

Labels sugeridos:

| Enum | Valor | Label |
| --- | --- | --- |
| `TipoNotificacion` | `1` | Solicitud de hora extra creada |
| `TipoNotificacion` | `2` | Solicitud de hora extra aprobada |
| `TipoNotificacion` | `3` | Solicitud de hora extra rechazada |
| `TipoNotificacion` | `4` | Solicitud de hora extra cancelada |
| `TipoNotificacion` | `5` | Solicitud de hora extra cumplida |
| `TipoNotificacion` | `6` | Solicitud de uso de horas creada |
| `TipoNotificacion` | `7` | Solicitud de uso de horas aprobada |
| `TipoNotificacion` | `8` | Solicitud de uso de horas rechazada |
| `TipoNotificacion` | `9` | Solicitud de uso de horas cancelada |
| `TipoNotificacion` | `10` | Movimiento de banco de horas creado |
| `TipoNotificacion` | `11` | Movimiento de banco de horas anulado |
| `TipoNotificacion` | `12` | Liquidación procesada |
| `TipoNotificacion` | `13` | Liquidación anulada |
| `TipoNotificacion` | `14` | Usuario modificado |
| `TipoNotificacion` | `15` | Asignación de jefe modificada |

## Roles y permisos de UI

Todos los endpoints de notificaciones operan sobre las notificaciones del usuario autenticado. No existen endpoints de gestión de notificaciones ajenas en el contrato actual.

- Cualquier usuario autenticado puede acceder a todas las rutas de este módulo.
- No hay rutas exclusivas por rol dentro del módulo de notificaciones.
- La diferencia entre roles afecta qué tipos de notificaciones recibe cada usuario, no qué endpoints puede usar.

## Reglas de negocio visibles en frontend

- Una notificación es no leída cuando `fechaLectura` es `null`.
- Una notificación es archivada cuando `fechaArchivado` no es `null`.
- El listado principal (`GET /mis`) excluye las notificaciones archivadas.
- El listado de archivadas (`GET /mis/archivadas`) incluye solo las archivadas.
- Marcar como leída una notificación ya leída no genera error; el backend lo ignora.
- Archivar una notificación ya archivada no genera error; el backend lo ignora.
- `GET /mis/no-leidas/cantidad` devuelve solo el total como número. Usarlo para la campana de notificaciones.
- `entidadRelacionada` es un string que identifica el tipo de entidad (por ejemplo `"SolicitudHoraExtra"`, `"LiquidacionHoraExtra"`, `"Usuario"`). `entidadRelacionadaId` es el id de esa entidad. Usar ambos para construir el link de navegación hacia la entidad.

## Tipos TypeScript sugeridos

```ts
type TipoNotificacionValue = 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 | 13 | 14 | 15;

export type NotificacionListItem = {
  id: number;
  tipo: TipoNotificacionValue;
  titulo: string;
  mensaje: string;
  entidadRelacionada?: string | null;
  entidadRelacionadaId?: number | null;
  fechaCreacion: string;
  fechaLectura?: string | null;
  leida: boolean;
};

export type NotificacionDetails = {
  id: number;
  usuarioDestinatarioId: number;
  tipo: TipoNotificacionValue;
  titulo: string;
  mensaje: string;
  entidadRelacionada?: string | null;
  entidadRelacionadaId?: number | null;
  fechaCreacion: string;
  fechaLectura?: string | null;
  fechaArchivado?: string | null;
  leida: boolean;
  archivada: boolean;
};

export type NotificacionesNoLeidas = {
  total: number;
};

export type ProblemDetails = {
  status?: number;
  title?: string;
  detail?: string;
};
```

## Endpoints disponibles

Todo usuario autenticado puede usar los siguientes endpoints.

| Método | Ruta | Uso |
| --- | --- | --- |
| `GET` | `/api/notificaciones/mis` | Listar notificaciones propias (excluye archivadas) |
| `GET` | `/api/notificaciones/mis/no-leidas/cantidad` | Contar notificaciones no leídas |
| `GET` | `/api/notificaciones/mis/archivadas` | Listar notificaciones archivadas |
| `GET` | `/api/notificaciones/mis/{id}` | Consultar detalle de una notificación |
| `POST` | `/api/notificaciones/mis/{id}/leer` | Marcar una notificación como leída |
| `POST` | `/api/notificaciones/mis/leer-todas` | Marcar todas las notificaciones como leídas |
| `POST` | `/api/notificaciones/mis/{id}/archivar` | Archivar una notificación |

Filtros de `GET /mis` y `GET /mis/archivadas`:

- `leida` (bool)
- `tipo` (número del enum `TipoNotificacion`)
- `fechaDesde` (DateOnly, formato `YYYY-MM-DD`)
- `fechaHasta` (DateOnly, formato `YYYY-MM-DD`)
- `entidadRelacionada` (string)
- `entidadRelacionadaId` (int)

Ejemplo con filtros:

```http
GET /api/notificaciones/mis?leida=false&tipo=2&fechaDesde=2026-07-01
GET /api/notificaciones/mis?entidadRelacionada=SolicitudHoraExtra&entidadRelacionadaId=45
GET /api/notificaciones/mis/archivadas?tipo=12
```

## Respuestas principales

### List item de notificación

```json
{
  "id": 101,
  "tipo": 2,
  "titulo": "Solicitud de hora extra aprobada",
  "mensaje": "Tu solicitud del 10/07/2026 fue aprobada por el jefe de sector.",
  "entidadRelacionada": "SolicitudHoraExtra",
  "entidadRelacionadaId": 45,
  "fechaCreacion": "2026-07-11T09:30:00",
  "fechaLectura": null,
  "leida": false
}
```

### Detalle de notificación

```json
{
  "id": 101,
  "usuarioDestinatarioId": 12,
  "tipo": 2,
  "titulo": "Solicitud de hora extra aprobada",
  "mensaje": "Tu solicitud del 10/07/2026 fue aprobada por el jefe de sector.",
  "entidadRelacionada": "SolicitudHoraExtra",
  "entidadRelacionadaId": 45,
  "fechaCreacion": "2026-07-11T09:30:00",
  "fechaLectura": "2026-07-11T10:00:00",
  "fechaArchivado": null,
  "leida": true,
  "archivada": false
}
```

### Cantidad de no leídas

```json
{
  "total": 5
}
```

## Payloads de requests

Los endpoints `POST .../leer`, `POST .../leer-todas` y `POST .../archivar` no requieren body.

## Cliente API sugerido

Centralizar llamadas en un módulo dedicado, por ejemplo:

```text
src/features/notificaciones/api.ts
```

Ejemplo:

```ts
const BASE = "/api/notificaciones";

export async function listMisNotificaciones(params: Record<string, unknown>) {
  return apiFetchJson<NotificacionListItem[]>(
    `${BASE}/mis?${toQueryString(params)}`
  );
}

export async function countNoLeidas() {
  return apiFetchJson<NotificacionesNoLeidas>(
    `${BASE}/mis/no-leidas/cantidad`
  );
}

export async function listArchivadas(params: Record<string, unknown>) {
  return apiFetchJson<NotificacionListItem[]>(
    `${BASE}/mis/archivadas?${toQueryString(params)}`
  );
}

export async function getNotificacionById(id: number) {
  return apiFetchJson<NotificacionDetails>(`${BASE}/mis/${id}`);
}

export async function marcarComoLeida(id: number) {
  return apiFetchNoContent(`${BASE}/mis/${id}/leer`, { method: "POST" });
}

export async function marcarTodasComoLeidas() {
  return apiFetchNoContent(`${BASE}/mis/leer-todas`, { method: "POST" });
}

export async function archivar(id: number) {
  return apiFetchNoContent(`${BASE}/mis/${id}/archivar`, { method: "POST" });
}
```

## Rutas frontend sugeridas

### Panel de notificaciones (campana)

No requiere una ruta propia. Se implementa como un componente global en el layout principal.

Comportamiento:

- Mostrar el total de no leídas obtenido de `GET /mis/no-leidas/cantidad`.
- Al abrir el panel, llamar `GET /mis?leida=false` para mostrar las notificaciones pendientes más recientes.
- Mostrar como máximo las últimas N notificaciones no leídas en el dropdown.
- Incluir un link "Ver todas" que navega a la pantalla de listado completo.
- Actualizar el contador al cargar la aplicación y al volver al foco de la ventana.
- Opcionalmente, actualizar el contador con polling periódico mientras el usuario tiene la sesión activa.

### Listado de mis notificaciones

```text
/notificaciones/mis
```

Disponible para cualquier usuario autenticado.

Llamar:

```http
GET /api/notificaciones/mis
```

Mostrar:

- Filtros por estado (leídas / no leídas), tipo, fecha desde y fecha hasta.
- Tabla o listado con tipo, título, mensaje, fecha de creación y estado de lectura.
- Indicador visual para diferenciar leídas de no leídas.
- Acción de marcar como leída para notificaciones no leídas.
- Acción de archivar.
- Acción de ver detalle.
- Botón de "Marcar todas como leídas" visible cuando hay al menos una no leída.
- Link a la entidad relacionada cuando `entidadRelacionada` y `entidadRelacionadaId` están presentes.

### Detalle de notificación

```text
/notificaciones/mis/:id
```

Llamar:

```http
GET /api/notificaciones/mis/{id}
```

Mostrar:

- Tipo con label.
- Título y mensaje completo.
- Fecha de creación.
- Fecha de lectura si fue leída.
- Fecha de archivado si fue archivada.
- Link a la entidad relacionada si corresponde.
- Acción de archivar si no está archivada.

Al acceder al detalle, marcar automáticamente como leída si todavía no lo estaba.

### Listado de archivadas

```text
/notificaciones/archivadas
```

Llamar:

```http
GET /api/notificaciones/mis/archivadas
```

Mostrar:

- Mismos filtros que el listado principal.
- Tabla con tipo, título, mensaje, fecha de creación y fecha de archivado.
- No incluir la acción de archivar (ya están archivadas).
- Incluir link a la entidad relacionada.

## Navegación hacia la entidad relacionada

El campo `entidadRelacionada` identifica el tipo de entidad y `entidadRelacionadaId` su identificador. Usar ambos para construir el link de navegación.

Mapa de rutas sugerido:

| `entidadRelacionada` | Ruta sugerida |
| --- | --- |
| `SolicitudHoraExtra` | `/horas-extras/solicitudes/:id` |
| `LiquidacionHoraExtra` | `/horas-extras/liquidaciones/gestion/:id` |
| `SolicitudUsoHorasCompensatorias` | `/horas-compensatorias/uso/mis/:id` o `/horas-compensatorias/uso/gestion/:id` según rol |
| `MovimientoBancoHoras` | `/admin/banco-horas/movimientos/:id` |
| `Usuario` | `/perfil` cuando sea el usuario autenticado, o `/admin/usuarios/:id` cuando tenga permisos de gestión |

Si la ruta de destino no existe o el usuario no tiene acceso, no mostrar el link o mostrar un mensaje de acceso no disponible.

Si `entidadRelacionada` o `entidadRelacionadaId` son `null`, no mostrar link alguno.

## Estados visuales

Usar estilos consistentes:

| Caso | Estilo sugerido |
| --- | --- |
| Notificación no leída | Resaltado (fondo diferenciado, punto indicador o texto en negrita) |
| Notificación leída | Neutral |
| Notificación archivada | Opacidad reducida o badge "Archivada" |

Indicar visualmente el tipo de notificación usando un ícono o badge de color por categoría:

| Categoría | Tipos | Color sugerido |
| --- | --- | --- |
| Horas extras | `1`–`5` | Primario / azul |
| Uso horas compensatorias | `6`–`9` | Secundario / verde |
| Banco de horas | `10`–`11` | Informativo / cyan |
| Liquidaciones | `12`–`13` | Advertencia / naranja |
| Usuarios y asignaciones | `14`–`15` | Neutral / gris |

## Query strings

No enviar parámetros vacíos, `null`, `undefined` o strings en blanco. Construir query strings con la utilidad común del proyecto:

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
  "status": 404,
  "title": "Not Found",
  "detail": "Notificacion no encontrada."
}
```

Casos esperados:

| Status | Causa habitual | UI sugerida |
| --- | --- | --- |
| `401` | Token faltante, inválido o expirado | Limpiar sesión y redirigir a login |
| `404` | Notificación inexistente o pertenece a otro usuario | Mostrar mensaje y volver al listado |

El backend devuelve `404` tanto para notificaciones inexistentes como para notificaciones que pertenecen a otro usuario. No distinguir entre ambos casos en la UI.

En acciones mutantes (marcar como leída, archivar), deshabilitar el botón mientras el request está pendiente para evitar dobles envíos.

## Cache e invalidación

Query keys sugeridas:

```ts
["notificaciones", "mis", filters]
["notificaciones", "mis", id]
["notificaciones", "archivadas", filters]
["notificaciones", "no-leidas-count"]
```

Invalidar:

- Al marcar como leída: detalle afectado, listado propio y contador de no leídas.
- Al marcar todas como leídas: listado propio y contador de no leídas.
- Al archivar: listado propio, listado de archivadas y detalle afectado.

El contador de no leídas debe actualizarse de forma optimista en acciones de lectura para mejorar la percepción de respuesta.

## Polling y actualización periódica

Para mantener el contador de no leídas actualizado sin recargar la página:

- Implementar polling periódico sobre `GET /mis/no-leidas/cantidad` con un intervalo razonable (por ejemplo, cada 60 segundos).
- Si se usa TanStack Query, configurar `refetchInterval` en la query del contador.
- Al volver al foco de la ventana (`window.addEventListener('focus', ...)`), refrescar el contador y el listado del panel.
- No hacer polling del listado completo; solo del contador para minimizar carga en el backend.

Ejemplo con TanStack Query:

```ts
const { data: noLeidas } = useQuery({
  queryKey: ["notificaciones", "no-leidas-count"],
  queryFn: countNoLeidas,
  refetchInterval: 60_000,
  refetchOnWindowFocus: true
});
```

## Componente de campana global

Implementar un componente reutilizable `NotificacionesBell` en el layout principal:

```text
src/components/layout/NotificacionesBell.tsx
```

Comportamiento:

- Mostrar el ícono de campana con un badge numérico cuando `total > 0`.
- Si `total === 0`, mostrar la campana sin badge o con badge vacío.
- Al hacer clic, abrir un dropdown con las últimas notificaciones no leídas.
- Cada ítem del dropdown debe mostrar: tipo (ícono o badge), título, mensaje truncado y fecha relativa.
- Cada ítem debe permitir:
  - Navegar al detalle de la notificación.
  - Navegar directamente a la entidad relacionada si existe.
  - Marcar como leída sin navegar.
- Incluir al pie del dropdown: "Marcar todas como leídas" y "Ver todas".

## Validaciones de formulario

El módulo de notificaciones no tiene formularios de creación. Solo se valida:

- En el filtro de listado: no enviar parámetros vacíos.
- En la navegación a entidad relacionada: validar que `entidadRelacionada` y `entidadRelacionadaId` no sean `null` antes de construir el link.

## Limitaciones del contrato actual

- No existe endpoint para eliminar notificaciones. El archivado es la operación de ocultamiento disponible.
- No existe endpoint administrativo para gestionar notificaciones de otros usuarios.
- No existe paginación en los listados. El frontend debe estar preparado para respuestas completas o solicitar paginación si el volumen será alto.
- No existe endpoint de WebSocket o Server-Sent Events para notificaciones en tiempo real. La actualización debe implementarse con polling o con invalidación de cache en acciones de otros módulos.
- Los enums se exponen como números. Si se prefiere string en frontend, agregar `JsonStringEnumConverter` en backend y actualizar este documento.
- No existe endpoint para restaurar una notificación archivada al listado principal.

## Integración con otros módulos

Las notificaciones se generan automáticamente en el backend al ocurrir eventos en otros módulos. La UI debe aprovechar `entidadRelacionada` y `entidadRelacionadaId` para guiar al usuario hacia la acción relevante.

Acciones que generan notificaciones (referencia):

| Evento | Destinatario |
| --- | --- |
| Solicitud de hora extra creada | Jefes activos del empleado |
| Solicitud de hora extra aprobada por jefe | Empleado; Recursos Humanos (para acción posterior) |
| Solicitud de hora extra rechazada | Empleado |
| Solicitud de hora extra cancelada | Empleado, jefes relacionados; Recursos Humanos si ya estaba pendiente de RRHH o aprobada |
| Solicitud de hora extra cumplida (paga) | Recursos Humanos |
| Solicitud de hora extra cumplida (compensatoria) | Empleado; además puede recibir `MovimientoBancoHorasCreado` por el crédito generado |
| Solicitud de uso de horas creada | Jefes activos del empleado |
| Solicitud de uso de horas aprobada | Empleado |
| Solicitud de uso de horas rechazada | Empleado |
| Solicitud de uso de horas cancelada | Empleado, salvo cuando el empleado cancela su propia solicitud |
| Movimiento de banco de horas creado | Empleado |
| Movimiento de banco de horas anulado | Empleado |
| Liquidación procesada | Empleado |
| Liquidación anulada | Empleado |
| Usuario modificado | Usuario afectado |
| Asignación de jefe modificada | Empleado y jefe afectados |

Cuando el usuario que ejecuta una acción es también el destinatario natural de esa acción, el backend puede evitar la auto-notificación. El frontend no debe inferir ni crear notificaciones faltantes; solo mostrar las recibidas desde `/api/notificaciones`.

No replicar esta lógica en frontend. El backend es quien decide a quién notificar.

## Checklist de implementación

- Definir tipos TypeScript y mapa de labels para `TipoNotificacion`.
- Crear cliente API del módulo.
- Implementar componente global `NotificacionesBell` con polling de contador.
- Implementar pantalla de listado de notificaciones propias con filtros.
- Implementar navegación a entidad relacionada desde notificaciones.
- Implementar acción de marcar como leída individual.
- Implementar acción de marcar todas como leídas.
- Implementar acción de archivar.
- Implementar pantalla de detalle con marcado automático de lectura al abrir.
- Implementar pantalla de notificaciones archivadas.
- Invalidar cache correctamente tras cada acción mutante.
- Cubrir errores `401` y `404`.
- Deshabilitar acciones mientras el request está pendiente para evitar dobles envíos.
- Aplicar estilos diferenciados para leídas, no leídas y archivadas.
- Aplicar íconos o badges de color por categoría de tipo de notificación.
