# Banco de horas - instrucciones para frontend

## Objetivo

Este documento define las instrucciones para desarrollar el modulo frontend de banco de horas compensatorias usando el contrato actual del backend.

Debe cubrir:

- Consulta de saldo propio del empleado.
- Consulta de movimientos propios.
- Consulta de saldos por Recursos Humanos y administradores.
- Registro de ajustes positivos, ajustes negativos y saldos iniciales.
- Anulacion de movimientos.
- Consulta de detalle de movimientos.
- Integracion visual con solicitudes de horas extras y solicitudes de uso de horas compensatorias.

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
/api/banco-horas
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

## Roles del modulo

Roles disponibles:

- `Empleado`
- `Jefe`
- `RecursosHumanos`
- `Administrador`

Reglas de navegacion:

- Cualquier usuario autenticado puede acceder a "Mi banco de horas".
- `RecursosHumanos` puede acceder a gestion de saldos, movimientos y ajustes.
- `Administrador` puede acceder a las mismas acciones de gestion que `RecursosHumanos`.
- `Jefe` no tiene endpoints propios en el contrato actual de banco de horas. Si necesita consultar saldos de empleados asignados, debe implementarse un endpoint especifico o usar datos derivados de otros modulos con autorizacion backend.
- La UI no debe mostrar acciones de ajuste o anulacion a usuarios sin rol `RecursosHumanos` o `Administrador`.

No usar solo permisos de UI como seguridad. El backend sigue siendo la autoridad.

## Fechas, horas y enums

### DateTime

Los filtros `fechaDesde` y `fechaHasta` se envian como DateTime. Para busquedas por dia completo, construir el rango de forma explicita:

```text
fechaDesde=2026-07-18T00:00:00
fechaHasta=2026-07-18T23:59:59
```

Los campos `fechaMovimiento`, `fechaCreacion` y `fechaAnulacion` llegan como DateTime. Mostrarlos en zona local solo en la capa de presentacion.

### Enums

El backend actual no configura `JsonStringEnumConverter`, por lo que el frontend debe enviar y esperar enums como numeros.

```ts
export const TipoMovimientoBancoHoras = {
  Credito: 1,
  Debito: 2,
  AjustePositivo: 3,
  AjusteNegativo: 4,
  Reversion: 5
} as const;

export const EstadoSaldoBancoHoras = {
  Positivo: 1,
  Cero: 2,
  Negativo: 3
} as const;
```

Crear mapas de labels en frontend, no mostrar numeros crudos en UI.

Labels sugeridos:

| Enum | Valor | Label |
| --- | --- | --- |
| `TipoMovimientoBancoHoras` | `1` | Credito |
| `TipoMovimientoBancoHoras` | `2` | Debito |
| `TipoMovimientoBancoHoras` | `3` | Ajuste positivo |
| `TipoMovimientoBancoHoras` | `4` | Ajuste negativo |
| `TipoMovimientoBancoHoras` | `5` | Reversion |
| `EstadoSaldoBancoHoras` | `1` | Saldo positivo |
| `EstadoSaldoBancoHoras` | `2` | Saldo cero |
| `EstadoSaldoBancoHoras` | `3` | Saldo negativo |

## Tipos TypeScript sugeridos

```ts
type TipoMovimientoBancoHorasValue = 1 | 2 | 3 | 4 | 5;
type EstadoSaldoBancoHorasValue = 1 | 2 | 3;

export type BancoHorasSaldo = {
  empleadoId: number;
  empleado: string;
  legajo: string;
  sectorId: number;
  sector: string;
  saldoTotalMinutos: number;
  saldoHorasYMinutos: string;
  creditosAcumuladosMinutos: number;
  debitosAcumuladosMinutos: number;
};

export type BancoHorasMovimientoListItem = {
  id: number;
  empleadoId: number;
  empleado: string;
  legajo: string;
  tipoMovimiento: TipoMovimientoBancoHorasValue;
  cantidadMinutos: number;
  impactoSaldoMinutos: number;
  fechaMovimiento: string;
  motivo: string;
  anulado: boolean;
  solicitudHoraExtraId?: number | null;
  solicitudUsoHorasCompensatoriasId?: number | null;
  movimientoRelacionadoId?: number | null;
};

export type BancoHorasMovimientoDetails = BancoHorasMovimientoListItem & {
  sectorId: number;
  sector: string;
  observaciones?: string | null;
  creadoPorUsuarioId: number;
  creadoPorUsuario: string;
  fechaCreacion: string;
  anuladoPorUsuarioId?: number | null;
  anuladoPorUsuario?: string | null;
  fechaAnulacion?: string | null;
  motivoAnulacion?: string | null;
};

export type RegistrarAjusteBancoHorasRequest = {
  empleadoId: number;
  cantidadMinutos: number;
  motivo: string;
  observaciones?: string | null;
  permitirSaldoNegativo?: boolean;
};

export type RegistrarSaldoInicialBancoHorasRequest = {
  empleadoId: number;
  cantidadMinutos: number;
  motivo: string;
  observaciones?: string | null;
  permitirSaldoNegativo?: boolean;
};

export type AnularMovimientoBancoHorasRequest = {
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

Todo usuario autenticado puede consultar su propio banco de horas. No requiere un rol administrativo.

| Metodo | Ruta | Rol | Uso |
| --- | --- | --- | --- |
| `GET` | `/api/banco-horas/mis/saldo` | Autenticado | Consultar mi saldo |
| `GET` | `/api/banco-horas/mis/movimientos` | Autenticado | Listar mis movimientos |

Filtros de `GET /mis/movimientos`:

- `fechaDesde`
- `fechaHasta`
- `tipoMovimiento`
- `solicitudHoraExtraId`
- `solicitudUsoHorasCompensatoriasId`
- `anulado`

Ejemplo:

```http
GET /api/banco-horas/mis/movimientos?fechaDesde=2026-07-01T00:00:00&fechaHasta=2026-07-31T23:59:59&anulado=false
```

### Jefe de sector

El contrato actual no expone endpoints especificos para `Jefe` dentro de `/api/banco-horas`.

Regla para UI:

- No mostrar una vista de banco de horas de empleados asignados al jefe salvo que se agregue un endpoint backend con esa autorizacion.
- Si el jefe necesita contexto al aprobar solicitudes de uso de horas compensatorias, usar el detalle de ese modulo y no llamar endpoints administrativos de banco de horas desde UI.

Endpoint sugerido solo si negocio confirma esta necesidad:

| Metodo | Ruta sugerida | Rol | Uso |
| --- | --- | --- | --- |
| `GET` | `/api/banco-horas/jefe/empleados/{empleadoId}/saldo` | `Jefe` | Consultar saldo de un empleado asignado al jefe |
| `GET` | `/api/banco-horas/jefe/empleados/{empleadoId}/movimientos` | `Jefe` | Consultar movimientos de un empleado asignado al jefe |

Esos endpoints no existen actualmente. Si se implementan, el backend debe validar que el empleado este asignado al jefe autenticado.

### Recursos Humanos

`RecursosHumanos` puede consultar saldos de empleados, listar saldos globales, registrar ajustes y anular movimientos.

| Metodo | Ruta | Rol | Uso |
| --- | --- | --- | --- |
| `GET` | `/api/banco-horas/rrhh/empleado/saldo` | `RecursosHumanos` | Consultar saldo de un empleado por `empleadoId` o `legajo` |
| `GET` | `/api/banco-horas/rrhh/saldos` | `RecursosHumanos` | Listar saldos para gestion |
| `POST` | `/api/banco-horas/rrhh/ajustes/positivo` | `RecursosHumanos` | Registrar ajuste positivo |
| `POST` | `/api/banco-horas/rrhh/ajustes/negativo` | `RecursosHumanos` | Registrar ajuste negativo |
| `POST` | `/api/banco-horas/rrhh/saldos-iniciales` | `RecursosHumanos` | Registrar saldo inicial |
| `POST` | `/api/banco-horas/rrhh/movimientos/{id}/anular` | `RecursosHumanos` | Anular movimiento |
| `GET` | `/api/banco-horas/rrhh/movimientos/{id}` | `RecursosHumanos` | Consultar detalle de movimiento |

Filtros de `GET /rrhh/empleado/saldo`:

- `empleadoId`
- `legajo`

Debe enviarse al menos uno. Si faltan ambos, el backend devuelve `400`.

Filtros de `GET /rrhh/saldos`:

- `sectorId`
- `empleadoId`
- `legajo`
- `estadoSaldo`

Reglas especificas:

- `cantidadMinutos` debe ser mayor a cero en ajustes positivos y negativos.
- `motivo` es obligatorio.
- Un ajuste negativo no puede superar el saldo disponible salvo que `permitirSaldoNegativo` sea `true`.
- Aunque el request permita `permitirSaldoNegativo`, solo `Administrador` puede autorizar saldo negativo. Para `RecursosHumanos`, no mostrar esa opcion.
- La anulacion siempre requiere motivo.
- No se pueden anular movimientos ya anulados.
- No se puede anular una `Reversion` desde el endpoint actual.

### Administrador

El contrato actual usa las mismas rutas `/rrhh` para `Administrador`. El atributo `[Authorize]` permite `Administrador` o `RecursosHumanos`.

| Metodo | Ruta | Rol | Uso |
| --- | --- | --- | --- |
| `GET` | `/api/banco-horas/rrhh/empleado/saldo` | `Administrador` | Consultar saldo de un empleado por `empleadoId` o `legajo` |
| `GET` | `/api/banco-horas/rrhh/saldos` | `Administrador` | Listar saldos para gestion |
| `POST` | `/api/banco-horas/rrhh/ajustes/positivo` | `Administrador` | Registrar ajuste positivo |
| `POST` | `/api/banco-horas/rrhh/ajustes/negativo` | `Administrador` | Registrar ajuste negativo |
| `POST` | `/api/banco-horas/rrhh/saldos-iniciales` | `Administrador` | Registrar saldo inicial |
| `POST` | `/api/banco-horas/rrhh/movimientos/{id}/anular` | `Administrador` | Anular movimiento |
| `GET` | `/api/banco-horas/rrhh/movimientos/{id}` | `Administrador` | Consultar detalle de movimiento |

Reglas especificas:

- El administrador puede usar `permitirSaldoNegativo: true` en ajuste negativo o saldo inicial negativo.
- Para acciones sensibles, mostrar confirmacion antes de enviar: ajuste negativo, saldo inicial negativo y anulacion.
- La UI debe registrar un motivo claro, no aceptar textos vacios o solo espacios.

## Payloads de requests

### Registrar ajuste positivo

```http
POST /api/banco-horas/rrhh/ajustes/positivo
```

```json
{
  "empleadoId": 12,
  "cantidadMinutos": 120,
  "motivo": "Correccion por carga historica",
  "observaciones": "Aprobado por RRHH",
  "permitirSaldoNegativo": false
}
```

### Registrar ajuste negativo

```http
POST /api/banco-horas/rrhh/ajustes/negativo
```

```json
{
  "empleadoId": 12,
  "cantidadMinutos": 60,
  "motivo": "Correccion de saldo",
  "observaciones": null,
  "permitirSaldoNegativo": false
}
```

### Registrar saldo inicial

```http
POST /api/banco-horas/rrhh/saldos-iniciales
```

```json
{
  "empleadoId": 12,
  "cantidadMinutos": 480,
  "motivo": "Saldo inicial al implementar sistema",
  "observaciones": "Migracion inicial",
  "permitirSaldoNegativo": false
}
```

Notas:

- En saldo inicial, `cantidadMinutos` puede ser positivo o negativo.
- Si `cantidadMinutos` es `0`, el backend devuelve `400`.
- Si el saldo inicial negativo supera el saldo disponible, solo `Administrador` puede enviarlo con `permitirSaldoNegativo: true`.

### Anular movimiento

```http
POST /api/banco-horas/rrhh/movimientos/35/anular
```

```json
{
  "motivo": "Movimiento duplicado"
}
```

## Cliente API sugerido

Centralizar llamadas en un modulo dedicado, por ejemplo:

```text
src/features/banco-horas/api.ts
```

Ejemplo:

```ts
const BASE = "/api/banco-horas";

export async function getMiSaldo() {
  return apiFetchJson<BancoHorasSaldo>(`${BASE}/mis/saldo`);
}

export async function listMisMovimientos(params: Record<string, unknown>) {
  return apiFetchJson<BancoHorasMovimientoListItem[]>(
    `${BASE}/mis/movimientos?${toQueryString(params)}`
  );
}

export async function listSaldosBancoHoras(params: Record<string, unknown>) {
  return apiFetchJson<BancoHorasSaldo[]>(
    `${BASE}/rrhh/saldos?${toQueryString(params)}`
  );
}

export async function registrarAjustePositivo(request: RegistrarAjusteBancoHorasRequest) {
  return apiFetchJson<BancoHorasMovimientoDetails>(`${BASE}/rrhh/ajustes/positivo`, {
    method: "POST",
    body: JSON.stringify(request)
  });
}

export async function anularMovimiento(id: number, motivo: string) {
  return apiFetchNoContent(`${BASE}/rrhh/movimientos/${id}/anular`, {
    method: "POST",
    body: JSON.stringify({ motivo })
  });
}
```

`toQueryString` debe omitir valores `null`, `undefined` y strings vacios.

## Pantallas recomendadas

### Mi banco de horas

Ruta sugerida:

```text
/banco-horas/mis
```

Disponible para cualquier usuario autenticado.

Contenido:

- Resumen de saldo actual.
- Creditos acumulados.
- Debitos acumulados.
- Tabla de movimientos propios.
- Filtros por fecha desde/hasta, tipo de movimiento, solicitud relacionada y anulados.

Columnas minimas de movimientos:

- Fecha.
- Tipo.
- Cantidad.
- Impacto en saldo.
- Motivo.
- Solicitud relacionada.
- Estado de anulacion.

No mostrar acciones de edicion ni anulacion en esta vista.

### Gestion de saldos

Ruta sugerida:

```text
/admin/banco-horas/saldos
```

Disponible para `Administrador` o `RecursosHumanos`.

Contenido:

- Tabla de saldos por empleado.
- Filtros por sector, empleado, legajo y estado de saldo.
- Acciones por fila:
  - Ver movimientos.
  - Registrar ajuste positivo.
  - Registrar ajuste negativo.
  - Registrar saldo inicial.

Columnas minimas:

- Empleado.
- Legajo.
- Sector.
- Saldo actual.
- Creditos acumulados.
- Debitos acumulados.
- Acciones.

### Movimientos de empleado

Ruta sugerida:

```text
/admin/banco-horas/empleados/:empleadoId/movimientos
```

Disponible para `Administrador` o `RecursosHumanos`.

Importante: el contrato actual no tiene un endpoint administrativo para listar movimientos de cualquier empleado. Solo existe detalle por movimiento y listado de movimientos propios.

Opciones:

- Implementar un endpoint backend nuevo para listar movimientos de empleado desde gestion.
- Mientras no exista, abrir solo el detalle de movimientos conocidos desde otra pantalla.

Endpoint backend sugerido:

| Metodo | Ruta sugerida | Rol | Uso |
| --- | --- | --- | --- |
| `GET` | `/api/banco-horas/rrhh/empleados/{empleadoId}/movimientos` | `Administrador` o `RecursosHumanos` | Listar movimientos de un empleado |

Filtros sugeridos:

- `fechaDesde`
- `fechaHasta`
- `tipoMovimiento`
- `solicitudHoraExtraId`
- `solicitudUsoHorasCompensatoriasId`
- `anulado`

### Detalle de movimiento

Ruta sugerida:

```text
/admin/banco-horas/movimientos/:id
```

Disponible para `Administrador` o `RecursosHumanos`.

Contenido:

- Datos del empleado.
- Tipo de movimiento.
- Cantidad e impacto en saldo.
- Motivo y observaciones.
- Usuario creador y fecha de creacion.
- Solicitud de hora extra relacionada, si corresponde.
- Solicitud de uso de horas compensatorias relacionada, si corresponde.
- Estado de anulacion, usuario anulador, fecha y motivo.
- Movimiento relacionado, si corresponde.

Acciones:

- Anular movimiento si no esta anulado y no es `Reversion`.

### Ajustes

Usar formularios o dialogs reutilizables para:

- Ajuste positivo.
- Ajuste negativo.
- Saldo inicial.

Validaciones frontend:

- `empleadoId` obligatorio.
- `cantidadMinutos` mayor a cero para ajustes.
- `cantidadMinutos` distinto de cero para saldo inicial.
- `motivo.trim()` obligatorio.
- `observaciones` opcional.
- `permitirSaldoNegativo` visible solo para `Administrador`.

Para cantidad, permitir carga como horas/minutos y convertir a minutos antes de enviar.

Ejemplo:

```ts
export function horasMinutosAMinutos(horas: number, minutos: number) {
  return horas * 60 + minutos;
}

export function formatMinutosFirmados(totalMinutos: number) {
  const sign = totalMinutos < 0 ? "-" : "";
  const abs = Math.abs(totalMinutos);
  return `${sign}${Math.floor(abs / 60)}h ${abs % 60}m`;
}
```

## Reglas de negocio que debe reflejar la UI

- El saldo se obtiene de movimientos, no se edita directamente.
- Creditos y ajustes positivos aumentan el saldo.
- Debitos y ajustes negativos disminuyen el saldo.
- Reversion impacta en sentido contrario al movimiento relacionado.
- Los movimientos anulados no forman parte del saldo vigente.
- Los movimientos confirmados no se editan.
- Para corregir, se registra otro movimiento o se anula el movimiento.
- Una solicitud de hora extra compensatoria cumplida genera un credito.
- Una solicitud de uso de horas compensatorias aprobada genera un debito.
- El sistema debe evitar movimientos duplicados para la misma solicitud.
- Un ajuste negativo no puede superar el saldo disponible salvo autorizacion administrativa.
- La anulacion exige motivo.
- Los saldos negativos deben resaltarse visualmente.

## Estados visuales

Usar estilos consistentes:

| Caso | Label sugerido | Estilo sugerido |
| --- | --- | --- |
| Saldo positivo | Positivo | Exito |
| Saldo cero | Sin saldo | Neutral |
| Saldo negativo | Negativo | Error |
| Movimiento vigente | Vigente | Neutral |
| Movimiento anulado | Anulado | Error o neutral fuerte |
| Credito | Credito | Exito |
| Debito | Debito | Advertencia |
| Ajuste positivo | Ajuste positivo | Informativo |
| Ajuste negativo | Ajuste negativo | Advertencia |
| Reversion | Reversion | Neutral |

Para valores de impacto:

- Mostrar positivos con signo `+`.
- Mostrar negativos con signo `-`.
- No depender solo del color para comunicar el sentido del movimiento.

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
| `400` | Validacion de request | Mostrar `detail` junto al formulario |
| `401` | Token faltante, invalido, expirado o rechazo del servicio | Limpiar sesion si aplica y volver a login |
| `403` | Rol insuficiente en `[Authorize]` | Mostrar acceso denegado |
| `404` | Empleado o movimiento no encontrado | Mostrar recurso no disponible |
| `409` | Error de persistencia o concurrencia | Mostrar `detail` y permitir reintentar |
| `422` | Regla de negocio | Mostrar `detail` sin cerrar sesion |
| `500` | Error inesperado | Mensaje generico |

En acciones mutantes, deshabilitar el boton mientras el request esta pendiente para evitar dobles envios.

## Query keys y cache

Si se usa TanStack Query o similar, separar keys por contexto:

```ts
["banco-horas", "mis", "saldo"]
["banco-horas", "mis", "movimientos", filters]
["banco-horas", "gestion", "saldo-empleado", empleadoIdOrLegajo]
["banco-horas", "gestion", "saldos", filters]
["banco-horas", "gestion", "movimiento", id]
["banco-horas", "gestion", "movimientos-empleado", empleadoId, filters]
```

Luego de registrar ajuste, registrar saldo inicial o anular movimiento:

- Invalidar saldos de gestion.
- Invalidar saldo propio si el empleado afectado es el usuario autenticado.
- Invalidar movimientos del empleado si existe la pantalla.
- Invalidar detalle del movimiento afectado.
- Invalidar solicitudes relacionadas si la pantalla muestra impacto cruzado.

## Componentes recomendados

Crear componentes reutilizables:

- `BancoHorasSaldoSummary`
- `BancoHorasSaldosTable`
- `BancoHorasMovimientosTable`
- `BancoHorasMovimientoTypeBadge`
- `BancoHorasSaldoBadge`
- `BancoHorasFilters`
- `BancoHorasMovimientoDetail`
- `RegistrarAjusteBancoHorasDialog`
- `RegistrarSaldoInicialDialog`
- `AnularMovimientoBancoHorasDialog`
- `MinutosInput`

Separar reglas de habilitacion de acciones en funciones puras:

```ts
export function canManageBancoHoras(roles: string[]) {
  return roles.includes("Administrador") || roles.includes("RecursosHumanos");
}

export function canAllowNegativeBalance(roles: string[]) {
  return roles.includes("Administrador");
}

export function canAnnulMovimiento(movimiento: BancoHorasMovimientoListItem | BancoHorasMovimientoDetails) {
  return !movimiento.anulado &&
    movimiento.tipoMovimiento !== TipoMovimientoBancoHoras.Reversion;
}

export function getImpactStyle(impactoSaldoMinutos: number) {
  if (impactoSaldoMinutos > 0) return "positive";
  if (impactoSaldoMinutos < 0) return "negative";
  return "neutral";
}
```

## UX minima esperada

- Mostrar skeleton o estado de carga en saldos y movimientos.
- Mostrar estado vacio cuando no haya movimientos.
- Mantener filtros en query string para poder compartir o refrescar la vista.
- Confirmar acciones sensibles: ajuste negativo, saldo inicial negativo y anulacion.
- En modales de anulacion o ajuste, enfocar automaticamente el campo de motivo.
- Preservar datos si el backend devuelve error corregible.
- Mostrar fechas y horas en formato local consistente.
- No mostrar acciones que el usuario no puede ejecutar por rol o estado.
- En saldos negativos, mostrar una advertencia textual ademas del color.

## Testing sugerido

Pruebas unitarias:

- Mapeo de labels de enums.
- Formato de minutos positivos, cero y negativos.
- Conversion de horas/minutos a minutos.
- Validaciones de ajuste positivo, ajuste negativo y saldo inicial.
- `canManageBancoHoras`, `canAllowNegativeBalance` y `canAnnulMovimiento`.
- Construccion de query string sin valores vacios.

Pruebas de integracion o e2e:

- Consultar saldo propio.
- Filtrar movimientos propios.
- Listar saldos como RRHH.
- Registrar ajuste positivo.
- Registrar ajuste negativo sin permitir saldo negativo.
- Intentar registrar ajuste negativo mayor al saldo y mostrar error `422` o `401` segun rol y payload.
- Registrar saldo inicial positivo.
- Anular movimiento con motivo obligatorio.
- Ver detalle de movimiento.
- Verificar acceso denegado para usuario sin rol de gestion en rutas administrativas.

## Pendientes de contrato backend

Antes de cerrar el modulo completo, alinear estos puntos:

- No existe endpoint administrativo para listar movimientos de cualquier empleado.
- No existen endpoints especificos para `Jefe`.
- Las rutas de gestion estan bajo `/rrhh`, aunque tambien las usa `Administrador`. Si se prefiere una semantica neutral, agregar aliases bajo `/gestion` o `/admin`.
- La anulacion actual marca el movimiento como anulado, pero no genera una reversion desde `BancoHorasService`. Confirmar si la trazabilidad esperada requiere crear movimiento inverso.
- Los listados no tienen paginacion; el frontend debe estar preparado para respuestas completas o pedir paginacion si el volumen sera alto.
- Los enums se exponen como numeros; si se prefiere string en frontend, agregar `JsonStringEnumConverter` en backend y actualizar este documento.

## Checklist de implementacion

- Crear tipos, constantes de enums y labels.
- Crear cliente API del modulo.
- Crear helpers de fecha, minutos, formato e impacto.
- Implementar rutas protegidas por rol.
- Implementar "Mi banco de horas".
- Implementar gestion de saldos para RRHH/admin.
- Implementar consulta de saldo por empleado o legajo.
- Implementar formularios de ajuste positivo, ajuste negativo y saldo inicial.
- Implementar detalle de movimiento.
- Implementar anulacion de movimiento.
- Agregar manejo uniforme de `ProblemDetails`.
- Agregar pruebas de reglas y helpers.
- Verificar contra Swagger con API local.
