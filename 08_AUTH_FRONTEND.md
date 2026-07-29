# Auth - documentacion de endpoints para frontend

## Objetivo

Este documento resume el contrato actual del modulo de autenticacion para desarrollar el frontend.

Incluye:

- Rutas disponibles.
- Headers requeridos.
- Cuerpos de request y response.
- Codigos de error esperados.
- Flujo recomendado de sesion.
- Roles disponibles para permisos de UI.

## Base API

En desarrollo, segun `TemplateAPI/Properties/launchSettings.json`, la API puede correr en:

- `http://localhost:5026`
- `https://localhost:7117`

Swagger esta disponible en ambiente `Development` en:

- `http://localhost:5026/swagger`
- `https://localhost:7117/swagger`

Todas las rutas de este modulo cuelgan de:

```text
/api/auth
```

## Formato general

### Headers

Para requests con body JSON:

```http
Content-Type: application/json
```

Para endpoints autenticados:

```http
Authorization: Bearer {token}
```

Aunque Swagger muestra `BearerFormat = JWT`, el token actual no es JWT. Es un token firmado propio con HMAC y debe tratarse como opaco desde el frontend.

### JSON

Los DTOs de C# usan PascalCase, pero ASP.NET Core serializa normalmente en camelCase. Los ejemplos de este documento usan camelCase, que es el formato recomendado para el frontend.

### Fechas

Las fechas se devuelven en UTC. El frontend debe mostrarlas en zona horaria local solo en la capa de presentacion.

Ejemplo:

```json
"expiraUtc": "2026-07-16T23:40:00.0000000Z"
```

## Roles

Los roles disponibles son:

- `Administrador`
- `Jefe`
- `Empleado`
- `RecursosHumanos`

Usos principales en frontend:

- `Administrador`: acceso a administracion de usuarios, roles, sectores y reset de password.
- `Jefe`: vistas de aprobacion de solicitudes asignadas a su sector/equipo.
- `Empleado`: vistas propias de solicitudes, banco de horas, liquidaciones y notificaciones.
- `RecursosHumanos`: vistas de RRHH, liquidaciones, banco de horas y solicitudes asociadas.

## Flujo recomendado de sesion

1. El usuario ingresa `nombreUsuario` y `password`.
2. El frontend llama `POST /api/auth/login`.
3. Si responde `200`, guardar `token`, `expiraUtc`, datos basicos del usuario, roles y sector.
4. En cada request protegido, enviar `Authorization: Bearer {token}`.
5. Al iniciar o refrescar la app, si existe token guardado, llamar `GET /api/auth/me`.
6. Si `GET /api/auth/me` responde `200`, reconstruir la sesion con la respuesta.
7. Si cualquier endpoint responde `401`, borrar la sesion local y redirigir a login.
8. Para cerrar sesion, llamar `POST /api/auth/logout` y luego borrar token/datos locales.

Importante: el logout actual no invalida tokens en servidor. La accion efectiva para el frontend es eliminar el token local.

## Resumen de endpoints

| Metodo | Ruta | Auth | Roles | Uso |
| --- | --- | --- | --- | --- |
| `POST` | `/api/auth/login` | No | - | Iniciar sesion |
| `POST` | `/api/auth/logout` | Si | Cualquier usuario autenticado | Cerrar sesion |
| `GET` | `/api/auth/me` | Si | Cualquier usuario autenticado | Obtener usuario actual |
| `PUT` | `/api/auth/me/password` | Si | Cualquier usuario autenticado | Cambiar password propio |
| `PUT` | `/api/auth/users/{id}/password` | Si | `Administrador` | Resetear password de otro usuario |

## Modelos compartidos

### SectorBrief

```ts
type SectorBrief = {
  id: number;
  nombre: string;
};
```

### AuthenticatedUser

```ts
type AuthenticatedUser = {
  usuarioId: number;
  nombreUsuario: string;
  nombre: string;
  apellido: string;
  activo: boolean;
  roles: string[];
  sector: SectorBrief | null;
};
```

### LoginResponse

```ts
type LoginResponse = {
  usuarioId: number;
  nombreUsuario: string;
  nombre: string;
  apellido: string;
  token: string;
  expiraUtc: string;
  roles: string[];
  sector: SectorBrief | null;
};
```

### ProblemDetails

Los errores controlados devuelven el formato `ProblemDetails`:

```ts
type ProblemDetails = {
  status?: number;
  title?: string;
  detail?: string;
};
```

Ejemplo:

```json
{
  "status": 401,
  "title": "No autorizado",
  "detail": "Credenciales invalidas."
}
```

Nota: los errores generados directamente por `[Authorize]`, como token faltante, token invalido o rol insuficiente, pueden devolver `401` o `403` sin este body.

## POST /api/auth/login

Autentica un usuario y devuelve el token de acceso.

### Request

No requiere token.

```http
POST /api/auth/login
Content-Type: application/json
```

Body:

```json
{
  "nombreUsuario": "bgutierrez",
  "password": "password-del-usuario"
}
```

Campos:

| Campo | Tipo | Requerido | Detalle |
| --- | --- | --- | --- |
| `nombreUsuario` | `string` | Si | Se hace `trim()` en backend. |
| `password` | `string` | Si | Password en texto plano solo durante el login. No guardarlo en frontend. |

### Response 200

```json
{
  "usuarioId": 1,
  "nombreUsuario": "bgutierrez",
  "nombre": "Bruno",
  "apellido": "Gutierrez",
  "token": "eyJVc2VySWQiOjEs...",
  "expiraUtc": "2026-07-16T23:40:00.0000000Z",
  "roles": ["Administrador"],
  "sector": {
    "id": 1,
    "nombre": "Administracion"
  }
}
```

### Errores

| Status | Causa probable | Body |
| --- | --- | --- |
| `400` | `nombreUsuario` vacio o `password` vacio | `ProblemDetails` con title `Solicitud invalida`. |
| `401` | Credenciales invalidas, usuario inactivo o eliminado logicamente | `ProblemDetails` con title `No autorizado`. |
| `500` | `AuthToken:Secret` no configurado | `ProblemDetails` con title `Error interno`. |

### Consideraciones frontend

- Guardar el `token` como credencial de sesion.
- Usar `roles` para habilitar o esconder navegacion/acciones.
- Usar `sector` para contexto de usuario, si aplica.
- No decodificar ni depender de la estructura interna del token.
- La respuesta incluye `expiraUtc`, pero actualmente hay una diferencia en backend: `AuthService` calcula `expiraUtc` como `DateTime.UtcNow + 12 horas`, mientras que la validez real del token se calcula con `AuthToken:ExpirationMinutes` y su default es `480` minutos. Hasta alinear esa configuracion/codigo, tratar `expiraUtc` como orientativo y reaccionar a `401` como fuente definitiva.

## POST /api/auth/logout

Cierra la sesion del usuario autenticado.

### Request

Requiere token.

```http
POST /api/auth/logout
Authorization: Bearer {token}
```

No requiere body.

### Response 204

Sin body.

### Errores

| Status | Causa probable |
| --- | --- |
| `401` | Token faltante, invalido o expirado. |

### Consideraciones frontend

- El backend actual no mantiene blacklist ni refresh tokens.
- Aunque el request falle por `401`, el frontend debe borrar la sesion local si el usuario pidio cerrar sesion.
- Limpiar token, usuario, roles y cualquier cache sensible.

## GET /api/auth/me

Devuelve los datos del usuario autenticado.

### Request

Requiere token.

```http
GET /api/auth/me
Authorization: Bearer {token}
```

### Response 200

```json
{
  "usuarioId": 1,
  "nombreUsuario": "bgutierrez",
  "nombre": "Bruno",
  "apellido": "Gutierrez",
  "activo": true,
  "roles": ["Administrador"],
  "sector": {
    "id": 1,
    "nombre": "Administracion"
  }
}
```

### Errores

| Status | Causa probable | Body |
| --- | --- | --- |
| `401` | Token faltante, invalido o expirado | Puede no incluir body. |
| `404` | El usuario del token ya no existe | `ProblemDetails` con title `No encontrado`. |

### Consideraciones frontend

- Usar este endpoint para rehidratar sesion al abrir la app.
- Si `activo` llega en `false`, conviene cerrar sesion local y volver al login, aunque el token haya sido aceptado.
- Si responde `401`, limpiar sesion local.

## PUT /api/auth/me/password

Cambia la password del usuario autenticado.

### Request

Requiere token.

```http
PUT /api/auth/me/password
Authorization: Bearer {token}
Content-Type: application/json
```

Body:

```json
{
  "passwordActual": "password-viejo",
  "passwordNueva": "password-nuevo"
}
```

Campos:

| Campo | Tipo | Requerido | Detalle |
| --- | --- | --- | --- |
| `passwordActual` | `string` | Si | Se valida contra la password actual. |
| `passwordNueva` | `string` | Si | No puede estar vacia. |

### Response 204

Sin body.

### Errores

| Status | Causa probable | Body |
| --- | --- | --- |
| `400` | `passwordActual` o `passwordNueva` vacio | `ProblemDetails` con title `Solicitud invalida`. |
| `401` | Token faltante/invalido/expirado o password actual incorrecto | Puede ser sin body por auth, o `ProblemDetails` si falla la password actual. |
| `404` | Usuario no encontrado | `ProblemDetails` con title `No encontrado`. |

### Consideraciones frontend

- Pedir confirmacion de nueva password en frontend, aunque el backend no tenga campo `confirmPassword`.
- No enviar `confirmPassword` al backend.
- Tras un `204`, mostrar confirmacion y opcionalmente pedir nuevo login si se define esa regla de producto.
- El backend no aplica actualmente reglas de complejidad o longitud minima mas alla de no vacio.

## PUT /api/auth/users/{id}/password

Restablece la password de un usuario desde una cuenta administradora.

### Request

Requiere token con rol `Administrador`.

```http
PUT /api/auth/users/5/password
Authorization: Bearer {token}
Content-Type: application/json
```

Body:

```json
{
  "passwordNueva": "password-temporal"
}
```

Parametros:

| Parametro | Tipo | Requerido | Detalle |
| --- | --- | --- | --- |
| `id` | `number` | Si | Id del usuario al que se le restablece la password. |

Campos:

| Campo | Tipo | Requerido | Detalle |
| --- | --- | --- | --- |
| `passwordNueva` | `string` | Si | Nueva password asignada por el administrador. |

### Response 204

Sin body.

### Errores

| Status | Causa probable | Body |
| --- | --- | --- |
| `400` | `passwordNueva` vacio | `ProblemDetails` con title `Solicitud invalida`. |
| `401` | Token faltante, invalido o expirado | Puede no incluir body. |
| `403` | Usuario autenticado sin rol `Administrador` | Puede no incluir body. |
| `404` | Usuario destino no encontrado | `ProblemDetails` con title `No encontrado`. |

### Consideraciones frontend

- Mostrar esta accion solo a usuarios con rol `Administrador`.
- Pedir confirmacion antes de ejecutar el reset.
- No mostrar ni almacenar la password temporal luego de enviarla.
- Definir en UI si el administrador debe copiar manualmente la password temporal o si se comunicara por otro canal.

## Manejo recomendado de errores

### 400

Errores de validacion simple. Mostrar `detail` al usuario.

Ejemplo:

```json
{
  "status": 400,
  "title": "Solicitud invalida",
  "detail": "La nueva contrasena es obligatoria."
}
```

### 401

Puede significar:

- Credenciales invalidas en login.
- Token faltante.
- Token invalido.
- Token expirado.
- Password actual incorrecto en cambio de password.

Recomendacion:

- En login: mostrar error de credenciales usando `detail` si existe.
- En endpoints protegidos: limpiar sesion local y redirigir a login.

### 403

Usuario autenticado sin rol suficiente. Mostrar pantalla o mensaje de acceso denegado, sin cerrar sesion necesariamente.

### 404

El recurso no existe o ya no esta disponible. Mostrar `detail` si existe.

### 500

Error interno. Para login puede ocurrir si falta configurar `AuthToken:Secret`. En frontend mostrar mensaje generico y revisar logs/configuracion del backend.

## Cliente HTTP sugerido

Ejemplo con `fetch`:

```ts
const API_BASE_URL = "http://localhost:5026";

export async function login(nombreUsuario: string, password: string): Promise<LoginResponse> {
  const response = await fetch(`${API_BASE_URL}/api/auth/login`, {
    method: "POST",
    headers: {
      "Content-Type": "application/json"
    },
    body: JSON.stringify({ nombreUsuario, password })
  });

  if (!response.ok) {
    throw await response.json().catch(() => ({
      status: response.status,
      title: "Error",
      detail: "No se pudo iniciar sesion."
    }));
  }

  return response.json();
}

export async function apiFetch(path: string, options: RequestInit = {}) {
  const token = localStorage.getItem("auth.token");

  const response = await fetch(`${API_BASE_URL}${path}`, {
    ...options,
    headers: {
      "Content-Type": "application/json",
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
      ...options.headers
    }
  });

  if (response.status === 401) {
    localStorage.removeItem("auth.token");
    localStorage.removeItem("auth.user");
    // Redirigir a login desde la capa de routing de la app.
  }

  return response;
}
```

## Estado local minimo sugerido

```ts
type AuthState = {
  token: string | null;
  user: AuthenticatedUser | null;
  expiraUtc: string | null;
  isAuthenticated: boolean;
  roles: string[];
};
```

Reglas utiles:

- `isAuthenticated = Boolean(token && user)`.
- `hasRole("Administrador")` para proteger rutas de administracion.
- `hasAnyRole(["Administrador", "RecursosHumanos"])` para modulos de gestion RRHH.
- Ante `401`, limpiar todo el `AuthState`.

## Pendientes o riesgos para alinear con backend

- Configurar `AuthToken:Secret`; sin eso el login falla al crear el token.
- Alinear `expiraUtc` con la expiracion real del token. Hoy `expiraUtc` sale de una constante de 12 horas y el token usa `AuthToken:ExpirationMinutes`, default `480`.
- Definir reglas de complejidad de password si el producto las necesita.
- Definir si se requiere refresh token. Actualmente no existe endpoint de refresh.
- Definir politica de CORS si el frontend corre en otro origin. En `Program.cs` no hay configuracion CORS actualmente.
- Definir si el cambio/reset de password debe invalidar sesiones anteriores. Actualmente no invalida tokens emitidos.
