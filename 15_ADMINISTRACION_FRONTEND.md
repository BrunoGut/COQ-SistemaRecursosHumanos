# Administración - documentacion de endpoints para frontend

## Objetivo

Este documento resume los endpoints de administracion del sistema (usuarios, roles y sectores) para desarrollar el frontend.

## Base API

Ver base URL y headers en `08_AUTH_FRONTEND.md`. Todos los endpoints requieren:

```http
Authorization: Bearer {token}
```

## Resumen de endpoints

### Usuarios `/api/usuarios`

| Metodo | Ruta | Rol requerido | Descripcion |
| --- | --- | --- | --- |
| `POST` | `/api/usuarios` | `Administrador` | Crear usuario |
| `GET` | `/api/usuarios` | Cualquier autenticado | Listar usuarios (con filtros) |
| `GET` | `/api/usuarios/{id}` | Cualquier autenticado | Obtener usuario por id |
| `PUT` | `/api/usuarios/{id}` | `Administrador` | Actualizar usuario |
| `PATCH` | `/api/usuarios/{id}/estado` | `Administrador` | Activar o desactivar usuario |
| `GET` | `/api/usuarios/{id}/jefes` | Cualquier autenticado | Listar jefes de un empleado |
| `GET` | `/api/usuarios/{id}/empleados` | Cualquier autenticado | Listar empleados de un jefe |

### Roles `/api/roles`

| Metodo | Ruta | Rol requerido | Descripcion |
| --- | --- | --- | --- |
| `GET` | `/api/roles` | Cualquier autenticado | Listar roles disponibles |
| `GET` | `/api/roles/usuarios/{usuarioId}` | Cualquier autenticado | Roles asignados a un usuario |
| `POST` | `/api/roles/usuarios/{usuarioId}` | `Administrador` | Asignar rol a usuario |
| `DELETE` | `/api/roles/usuarios/{usuarioId}/{rolId}` | `Administrador` | Quitar rol a usuario |

### Sectores `/api/sectores`

| Metodo | Ruta | Rol requerido | Descripcion |
| --- | --- | --- | --- |
| `POST` | `/api/sectores` | `Administrador` | Crear sector |
| `GET` | `/api/sectores` | Cualquier autenticado | Listar sectores |
| `GET` | `/api/sectores/{id}` | Cualquier autenticado | Obtener sector por id |
| `PUT` | `/api/sectores/{id}` | `Administrador` | Actualizar sector |
| `PATCH` | `/api/sectores/{id}/estado` | `Administrador` | Activar o desactivar sector |
| `GET` | `/api/sectores/{id}/empleados` | Cualquier autenticado | Empleados de un sector |
| `GET` | `/api/sectores/{id}/jefes` | Cualquier autenticado | Jefes de un sector |

## Modelos compartidos

```ts
type UsuarioSimple = {
  id: number;
  nombreUsuario: string;
  nombre: string;
  apellido: string;
  legajo: string;
};

type UsuarioListItem = {
  id: number;
  nombreUsuario: string;
  nombre: string;
  apellido: string;
  legajo: string;
  activo: boolean;
  sectorId: number;
  sector: string;
  roles: string[];
};

type UsuarioDetails = {
  id: number;
  nombreUsuario: string;
  nombre: string;
  apellido: string;
  legajo: string;
  activo: boolean;
  sectorId: number;
  sector: string;
  roles: string[];
  jefes: UsuarioSimple[];
};

type RoleDto = {
  id: number;
  nombre: string;
};

type SectorDto = {
  id: number;
  nombre: string;
  activo: boolean;
};

type SectorDetails = {
  id: number;
  nombre: string;
  activo: boolean;
  empleados: UsuarioSimple[];
  jefes: UsuarioSimple[];
};
```

---

## Usuarios

### POST /api/usuarios

Crea un nuevo usuario y lo asigna a un sector con uno o mas roles. Las relaciones con jefes del sector se generan automaticamente.

**Body:**

```json
{
  "nombreUsuario": "jperez",
  "nombre": "Juan",
  "apellido": "Perez",
  "password": "password-inicial",
  "legajo": "L0042",
  "sectorId": 2,
  "rolIds": [2, 3]
}
```

| Campo | Tipo | Requerido | Detalle |
| --- | --- | --- | --- |
| `nombreUsuario` | `string` | Si | Unico en el sistema. |
| `nombre` | `string` | Si | |
| `apellido` | `string` | Si | |
| `password` | `string` | Si | Password inicial. El usuario deberia cambiarla luego. |
| `legajo` | `string` | Si | Unico en el sistema. |
| `sectorId` | `number` | Si | Debe ser un sector activo. |
| `rolIds` | `number[]` | Si | Al menos un rol. Usar los ids de `GET /api/roles`. |

**Response 201:** `UsuarioDetails` con `Location` header al nuevo recurso.

**Errores:**

| Status | Causa |
| --- | --- |
| `400` | Campos vacios o invalidos |
| `401` / `403` | Sin token o sin rol `Administrador` |
| `404` | Sector no encontrado |
| `409` | `nombreUsuario` o `legajo` ya existen |

---

### GET /api/usuarios

Lista usuarios con filtros opcionales por query string.

```http
GET /api/usuarios?nombre=Juan&apellido=&legajo=&nombreUsuario=&sectorId=2&rolId=3&activo=true
```

Todos los parametros son opcionales.

**Response 200:** `UsuarioListItem[]`

---

### GET /api/usuarios/{id}

**Response 200:** `UsuarioDetails` (incluye jefes actuales del empleado).

**Errores:**

| Status | Causa |
| --- | --- |
| `404` | Usuario no encontrado |

---

### PUT /api/usuarios/{id}

Actualiza todos los datos del usuario. Si cambia el sector, las relaciones con jefes se recalculan automaticamente.

**Body:**

```json
{
  "nombreUsuario": "jperez",
  "nombre": "Juan",
  "apellido": "Perez",
  "legajo": "L0042",
  "sectorId": 3,
  "rolIds": [2],
  "activo": true
}
```

**Response 200:** `UsuarioDetails` actualizado.

**Errores:**

| Status | Causa |
| --- | --- |
| `400` | Campos invalidos |
| `401` / `403` | Sin token o sin rol `Administrador` |
| `404` | Usuario o sector no encontrado |
| `409` | `nombreUsuario` o `legajo` ya existen en otro usuario |

> Nota: este endpoint reemplaza roles y sector completos. Incluir siempre todos los `rolIds` deseados, no solo los nuevos.

---

### PATCH /api/usuarios/{id}/estado

Activa o desactiva un usuario. Al desactivar, finaliza sus relaciones con jefes y empleados.

**Body:**

```json
{ "activo": false }
```

**Response 204**

---

### GET /api/usuarios/{id}/jefes

Devuelve los jefes activos asignados al empleado.

**Response 200:** `UsuarioSimple[]`

---

### GET /api/usuarios/{id}/empleados

Devuelve los empleados activos que el usuario (jefe) supervisa.

**Response 200:** `UsuarioSimple[]`

---

## Roles

### GET /api/roles

Lista todos los roles disponibles en el sistema. Usar para poblar selectores al crear/editar usuarios.

**Response 200:**

```json
[
  { "id": 1, "nombre": "Administrador" },
  { "id": 2, "nombre": "Jefe" },
  { "id": 3, "nombre": "Empleado" },
  { "id": 4, "nombre": "RecursosHumanos" }
]
```

---

### GET /api/roles/usuarios/{usuarioId}

Devuelve los roles activos asignados a un usuario.

**Response 200:** `RoleDto[]`

---

### POST /api/roles/usuarios/{usuarioId}

Asigna un rol adicional al usuario. Si ya lo tiene asignado activo, el backend puede rechazar o ignorar silenciosamente.

**Body:**

```json
{ "rolId": 2 }
```

**Response 204**

**Errores:**

| Status | Causa |
| --- | --- |
| `404` | Usuario o rol no encontrado |
| `401` / `403` | Sin token o sin rol `Administrador` |

> Al asignar rol `Jefe`, el sistema asigna automaticamente los empleados activos del sector al nuevo jefe.

---

### DELETE /api/roles/usuarios/{usuarioId}/{rolId}

Quita un rol asignado al usuario.

**Response 204**

**Errores:**

| Status | Causa |
| --- | --- |
| `404` | Usuario o rol no encontrado |
| `401` / `403` | Sin token o sin rol `Administrador` |

> Al quitar el rol `Jefe`, se finalizan automaticamente las asignaciones de empleados de ese jefe.

---

## Sectores

### POST /api/sectores

**Body:**

```json
{ "nombre": "Contabilidad" }
```

**Response 201:** `SectorDto`

**Errores:**

| Status | Causa |
| --- | --- |
| `400` | Nombre vacio |
| `409` | Nombre ya existe |
| `401` / `403` | Sin token o sin rol `Administrador` |

---

### GET /api/sectores

Listar sectores. Filtro opcional por estado:

```http
GET /api/sectores?activo=true
```

**Response 200:** `SectorDto[]`

---

### GET /api/sectores/{id}

**Response 200:** `SectorDetails` (incluye empleados y jefes activos del sector).

**Errores:**

| Status | Causa |
| --- | --- |
| `404` | Sector no encontrado |

---

### PUT /api/sectores/{id}

Solo permite cambiar el nombre del sector.

**Body:**

```json
{ "nombre": "Contabilidad General" }
```

**Response 200:** `SectorDto`

**Errores:**

| Status | Causa |
| --- | --- |
| `400` | Nombre vacio |
| `404` | Sector no encontrado |
| `409` | Nombre ya existe en otro sector |
| `401` / `403` | Sin token o sin rol `Administrador` |

---

### PATCH /api/sectores/{id}/estado

**Body:**

```json
{ "activo": false }
```

**Response 204**

> Desactivar un sector no reasigna automaticamente sus empleados ni invalida sesiones. Verificar que los usuarios del sector queden en un estado consistente desde la UI.

---

### GET /api/sectores/{id}/empleados

Empleados activos del sector.

**Response 200:** `UsuarioSimple[]`

---

### GET /api/sectores/{id}/jefes

Jefes activos del sector.

**Response 200:** `UsuarioSimple[]`

---

## Manejo de errores

Misma convencion que `08_AUTH_FRONTEND.md`. Los errores de negocio devuelven `ProblemDetails`:

```ts
type ProblemDetails = {
  status?: number;
  title?: string;
  detail?: string;
};
```

| Status | Accion sugerida |
| --- | --- |
| `400` | Mostrar `detail` como mensaje de validacion |
| `401` | Limpiar sesion y redirigir a login |
| `403` | Mostrar pantalla de acceso denegado |
| `404` | Mostrar mensaje de recurso no encontrado |
| `409` | Mostrar `detail` (ej: "El nombre de usuario ya existe") |

## Consideraciones de UI

- Mostrar las acciones de `Administrador` solo cuando `hasRole("Administrador")`.
- El endpoint `PUT /api/usuarios/{id}` es un reemplazo completo: siempre enviar todos los campos incluyendo los `rolIds` completos.
- Al crear un usuario, el sector debe estar activo. Filtrar el selector con `GET /api/sectores?activo=true`.
- Obtener los ids de roles desde `GET /api/roles` antes de renderizar el formulario de usuario.
- La asignacion de jefes es automatica; no hay endpoint manual para gestionarla.
- Al desactivar un sector que tiene usuarios, considerar advertir al administrador desde la UI.
