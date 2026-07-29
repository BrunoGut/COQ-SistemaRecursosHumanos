    # Reportes - documentación para frontend

## Objetivo y acceso

Este módulo reúne indicadores, gráficos, tablas, reportes consolidados y exportaciones relacionados con horas extras, banco de horas y liquidaciones.

Base de las rutas:

```text
/api/reportes
```

Todos los endpoints requieren:

```http
Authorization: Bearer {token}
```

Solo pueden acceder usuarios con alguno de estos roles:

- `Administrador`
- `RecursosHumanos`

Ocultar la entrada de navegación y las acciones del módulo para cualquier otro rol. Ante `401`, cerrar la sesión local; ante `403`, mostrar una pantalla de acceso no autorizado.

Los DTOs de C# se serializan en `camelCase`. Los enums se reciben y envían como **números**; convertirlos a etiquetas en la interfaz.

---

## Convenciones de datos

- Las fechas de filtro y los campos `fechaDesde`, `fechaHasta` y `fecha` usan `YYYY-MM-DD`.
- `horaEntrada` y `horaSalida` usan `HH:mm:ss` (pueden presentarse como `HH:mm`).
- `fechaProcesamiento` y `ultimoMovimiento` son `DateTime`; llegan como texto ISO 8601 y deben convertirse a la zona local solo al mostrarlos.
- Todas las duraciones y saldos se expresan en **minutos enteros**. Usar una utilidad compartida para presentar $h = \lfloor minutos / 60 \rfloor$ y $m = minutos \bmod 60$.
- No incluir en la query filtros con valor `null`, `undefined` ni cadena vacía.
- Las respuestas de listados son arrays JSON, excepto `/detalle`, que entrega paginación.

---

## Filtros comunes

Todos los endpoints aceptan los filtros siguientes como parámetros de query. Los filtros se combinan entre sí y se aplican a toda la información devuelta.

| Parámetro | Tipo | Descripción |
| --- | --- | --- |
| `fechaDesde` | `string` | Fecha inicial inclusiva, formato `YYYY-MM-DD`. |
| `fechaHasta` | `string` | Fecha final inclusiva, formato `YYYY-MM-DD`. |
| `anio` | `number` | Año entre `2000` y `9999`. |
| `mes` | `number` | Mes de `1` a `12`; exige enviar también `anio`. |
| `empleadoId` | `number` | Id del empleado. |
| `legajo` | `string` | Legajo del empleado. |
| `sectorId` | `number` | Id del sector. |
| `tipoCompensacion` | `1 \| 2` | Tipo de compensación. |
| `estadoSolicitud` | `1 \| 2 \| 3 \| 4 \| 5 \| 6` | Estado de la solicitud. |
| `estadoAprobacionJefeSector` | `1 \| 2 \| 3` | Estado de aprobación del jefe. |
| `estadoAprobacionRrhh` | `1 \| 2 \| 3` | Estado de aprobación de RR. HH. |
| `cumplidas` | `boolean` | Filtra solicitudes cumplidas o no cumplidas. |
| `liquidadas` | `boolean` | Filtra solicitudes liquidadas o no liquidadas. |
| `tipoMovimientoBancoHoras` | `1 \| 2 \| 3 \| 4 \| 5` | Tipo de movimiento del banco de horas. |

Validaciones que el frontend debe anticipar:

- `fechaDesde` no puede ser posterior a `fechaHasta`.
- `mes` requiere `anio`.
- `anio` debe estar entre `2000` y `9999` y `mes` entre `1` y `12`.

Ejemplo de query:

```text
/api/reportes/resumen?fechaDesde=2026-01-01&fechaHasta=2026-06-30&sectorId=4&cumplidas=true
```

---

## Valores de enums

```ts
export type TipoCompensacion = 1 | 2;
export const tipoCompensacionLabel: Record<TipoCompensacion, string> = {
  1: "Paga",
  2: "Compensatoria",
};

export type EstadoSolicitud = 1 | 2 | 3 | 4 | 5 | 6;
export const estadoSolicitudLabel: Record<EstadoSolicitud, string> = {
  1: "Pendiente de aprobación del jefe",
  2: "Pendiente de aprobación de RR. HH.",
  3: "Aprobada",
  4: "Rechazada",
  5: "Cancelada",
  6: "Cumplida",
};

export type EstadoAprobacion = 1 | 2 | 3;
export const estadoAprobacionLabel: Record<EstadoAprobacion, string> = {
  1: "Pendiente",
  2: "Aprobada",
  3: "Rechazada",
};

export type TipoMovimientoBancoHoras = 1 | 2 | 3 | 4 | 5;
export const tipoMovimientoBancoHorasLabel: Record<TipoMovimientoBancoHoras, string> = {
  1: "Crédito",
  2: "Débito",
  3: "Ajuste positivo",
  4: "Ajuste negativo",
  5: "Reversión",
};

export type EstadoLiquidacion = 1 | 2 | 3;
export const estadoLiquidacionLabel: Record<EstadoLiquidacion, string> = {
  1: "Pendiente",
  2: "Procesada",
  3: "Anulada",
};
```

---

## Resumen de endpoints

| Método | Ruta | Uso de UI |
| --- | --- | --- |
| `GET` | `/resumen` | Tarjetas principales del tablero. |
| `GET` | `/horas-por-periodo` | Gráfico de evolución de horas pagas y compensatorias. |
| `GET` | `/horas-por-sector` | Barras de horas extras por sector. |
| `GET` | `/horas-por-empleado` | Ranking de horas extras por empleado. |
| `GET` | `/solicitudes-por-estado` | Distribución de solicitudes por estado. |
| `GET` | `/solicitudes-por-compensacion` | Comparativo pagas vs. compensatorias. |
| `GET` | `/banco-por-sector` | Saldo de banco de horas por sector. |
| `GET` | `/banco-por-empleado` | Ranking de empleados con mayor saldo. |
| `GET` | `/movimientos-banco-por-periodo` | Evolución de créditos y débitos. |
| `GET` | `/liquidaciones-por-periodo` | Liquidaciones por período. |
| `GET` | `/detalle` | Tabla de solicitudes paginada y ordenable. |
| `GET` | `/empleados/{empleadoId}` | Ficha consolidada de empleado. |
| `GET` | `/sectores/{sectorId}` | Ficha consolidada de sector. |
| `GET` | `/liquidaciones` | Tabla o vista de detalle de liquidaciones. |
| `GET` | `/exportar` | Descarga CSV o XLSX del detalle filtrado. |

Todas las rutas anteriores se prefijan con `/api/reportes` y aceptan los filtros comunes.

---

## Modelos de respuesta

```ts
type ReporteResumen = {
  totalMinutosHorasExtras: number;
  cantidadSolicitudes: number;
  minutosPagos: number;
  solicitudesPagasCumplidas: number;
  solicitudesPendientesLiquidacion: number;
  solicitudesLiquidadas: number;
  minutosCompensatorios: number;
  solicitudesCompensatoriasCumplidas: number;
  solicitudesPendientesAprobacionJefe: number;
  solicitudesPendientesAprobacionRrhh: number;
  solicitudesAprobadas: number;
  solicitudesRechazadas: number;
  solicitudesCanceladas: number;
  solicitudesCumplidas: number;
  bancoHoras: {
    saldoTotalMinutos: number;
    creditosMinutos: number;
    debitosMinutos: number;
    ajustesPositivosMinutos: number;
    ajustesNegativosMinutos: number;
  };
  liquidaciones: {
    solicitudesPendientesLiquidacion: number;
    liquidacionesProcesadas: number;
    liquidacionesAnuladas: number;
    minutosLiquidados: number;
  };
};

type HorasPeriodo = {
  periodo: string;
  fechaDesde: string;
  fechaHasta: string;
  minutosPagos: number;
  minutosCompensatorios: number;
};

type HorasSector = {
  sectorId: number;
  sector: string;
  cantidadSolicitudes: number;
  cantidadMinutos: number;
};

type HorasEmpleado = {
  empleadoId: number;
  empleado: string;
  legajo: string;
  sectorId: number;
  sector: string;
  cantidadSolicitudes: number;
  cantidadMinutos: number;
};

type SolicitudesEstado = {
  estado: EstadoSolicitud;
  cantidadSolicitudes: number;
};

type Compensacion = {
  solicitudesPagas: number;
  solicitudesCompensatorias: number;
  minutosPagos: number;
  minutosCompensatorios: number;
};

type BancoSector = { sectorId: number; sector: string; saldoMinutos: number };

type BancoEmpleado = {
  empleadoId: number;
  empleado: string;
  legajo: string;
  sectorId: number;
  sector: string;
  creditosMinutos: number;
  debitosMinutos: number;
  ajustesMinutos: number;
  saldoMinutos: number;
  ultimoMovimiento: string | null;
};

type MovimientoBancoPeriodo = {
  periodo: string;
  fechaDesde: string;
  fechaHasta: string;
  minutosAcreditados: number;
  minutosDebitados: number;
};

type LiquidacionPeriodo = {
  periodo: string;
  cantidadLiquidaciones: number;
  minutosLiquidados: number;
};
```

### Tabla de detalle

```ts
type SolicitudReporteDetalle = {
  solicitudId: number;
  empleadoId: number;
  empleado: string;
  legajo: string;
  sectorId: number;
  sector: string;
  fecha: string;
  horaEntrada: string;
  horaSalida: string;
  cantidadMinutos: number;
  cantidadMinutosReal: number | null;
  tipoCompensacion: TipoCompensacion;
  estado: EstadoSolicitud;
  estadoAprobacionJefeSector: EstadoAprobacion;
  estadoAprobacionRrhh: EstadoAprobacion;
  cumplida: boolean;
  liquidada: boolean;
  jefeAprobador: string | null;
  usuarioRrhhAprobador: string | null;
};

type DetallePaginado = {
  elementos: SolicitudReporteDetalle[];
  totalRegistros: number;
  pagina: number;
  tamanoPagina: number;
};
```

Para la columna de duración, priorizar `cantidadMinutosReal` si no es `null`; de lo contrario usar `cantidadMinutos`.

### Reportes individuales y liquidaciones

```ts
type ReporteEmpleado = {
  empleadoId: number;
  empleado: string;
  legajo: string;
  sectorId: number;
  sector: string;
  cantidadSolicitudes: number;
  totalMinutosHorasExtras: number;
  minutosPagos: number;
  minutosCompensatorios: number;
  solicitudesRechazadas: number;
  solicitudesCanceladas: number;
  solicitudesCumplidas: number;
  saldoBancoMinutos: number;
  creditosBancoMinutos: number;
  debitosBancoMinutos: number;
  minutosLiquidados: number;
};

type ReporteSector = {
  sectorId: number;
  sector: string;
  cantidadEmpleados: number;
  cantidadSolicitudes: number;
  totalMinutosHorasExtras: number;
  minutosPagos: number;
  minutosCompensatorios: number;
  minutosLiquidados: number;
  saldoBancoMinutos: number;
  solicitudesAprobadas: number;
  solicitudesRechazadas: number;
};

type LiquidacionDetalle = {
  liquidacionId: number;
  periodo: string;
  solicitudId: number;
  empleadoId: number;
  empleado: string;
  legajo: string;
  sectorId: number;
  sector: string;
  cantidadMinutos: number;
  estado: EstadoLiquidacion;
  fechaProcesamiento: string | null;
  procesadoPor: string | null;
};
```

---

## Detalle de cada endpoint

### Indicadores y gráficos

| Ruta | Respuesta | Parámetros propios | Recomendación de presentación |
| --- | --- | --- | --- |
| `GET /resumen` | `ReporteResumen` | — | Tarjetas: total, pagas, compensatorias, solicitudes, banco y liquidaciones. |
| `GET /horas-por-periodo` | `HorasPeriodo[]` | `agrupacion` | Barras apiladas o agrupadas por `periodo`. |
| `GET /horas-por-sector` | `HorasSector[]` | — | Barras horizontales; ordenar por `cantidadMinutos` descendente en cliente si es necesario. |
| `GET /horas-por-empleado` | `HorasEmpleado[]` | `limite` | Ranking; cada elemento permite navegar a la ficha del empleado. |
| `GET /solicitudes-por-estado` | `SolicitudesEstado[]` | — | Donut o barras, usando `estadoSolicitudLabel`. |
| `GET /solicitudes-por-compensacion` | `Compensacion` | — | Donut para minutos y cifras de solicitudes como apoyo. |
| `GET /banco-por-sector` | `BancoSector[]` | — | Barras de `saldoMinutos`; un saldo puede ser negativo. |
| `GET /banco-por-empleado` | `BancoEmpleado[]` | `limite` | Ranking con créditos, débitos, ajustes, saldo y último movimiento. |
| `GET /movimientos-banco-por-periodo` | `MovimientoBancoPeriodo[]` | `agrupacion` | Barras agrupadas para acreditados y debitados. |
| `GET /liquidaciones-por-periodo` | `LiquidacionPeriodo[]` | — | Barras para minutos y cantidad de liquidaciones. |

#### Parámetro `agrupacion`

| Valor | Significado |
| --- | --- |
| `1` | Automática (predeterminado). Si no hay rango de fechas, usa mes; hasta 31 días usa día; hasta 180 usa semana; el resto usa mes. |
| `2` | Día. |
| `3` | Semana. |
| `4` | Mes. |

#### Parámetro `limite`

Usado por `/horas-por-empleado` y `/banco-por-empleado`:

- Predeterminado: `10`.
- Rango permitido: de `1` a `100`.
- Enviar `limite=10` para la vista inicial recomendada.

### Tabla de solicitudes

`GET /api/reportes/detalle` devuelve `DetallePaginado`.

Parámetros adicionales:

| Parámetro | Tipo | Predeterminado | Valores |
| --- | --- | --- | --- |
| `pagina` | `number` | `1` | Mayor o igual a `1`. |
| `tamanoPagina` | `number` | `50` | Entre `1` y `200`. |
| `campoOrden` | `number` | `1` | `1` Fecha, `2` Empleado, `3` Sector, `4` Duración, `5` Estado. |
| `descendente` | `boolean` | `true` | `true` para descendente, `false` para ascendente. |

Al cambiar página, orden o filtros, volver a solicitar el endpoint. No intentar paginar localmente. Usar `totalRegistros` para el total del control de paginación y `pagina`/`tamanoPagina` devueltos para mantener sincronizado el estado.

Ejemplo:

```text
/api/reportes/detalle?sectorId=4&pagina=1&tamanoPagina=25&campoOrden=1&descendente=true
```

Cada fila puede enlazar al detalle de la solicitud mediante `solicitudId`, al reporte individual mediante `empleadoId` y al reporte de sector mediante `sectorId`.

### Reportes consolidados

| Ruta | Respuesta | Resultado no encontrado |
| --- | --- | --- |
| `GET /api/reportes/empleados/{empleadoId}` | `ReporteEmpleado` | `404` |
| `GET /api/reportes/sectores/{sectorId}` | `ReporteSector` | `404` |

Ambos aceptan los filtros comunes. Los identificadores de ruta deben ser enteros positivos. No duplicar el identificador de ruta en `empleadoId` o `sectorId` de la query: el recurso se determina por el segmento de URL.

### Detalle de liquidaciones

`GET /api/reportes/liquidaciones` devuelve `LiquidacionDetalle[]` y acepta los filtros comunes. La respuesta no está paginada; prever estados de carga y vacío. Usar `estadoLiquidacionLabel` para el estado.

### Exportación

`GET /api/reportes/exportar` descarga todas las filas del detalle que cumplan los filtros comunes.

Parámetro adicional:

| Parámetro | Tipo | Predeterminado | Descripción |
| --- | --- | --- | --- |
| `formato` | `1 \| 2` | `2` | `1` CSV; `2` Excel (`.xlsx`). |

La respuesta es binaria, no JSON. El frontend debe solicitarla como `Blob`, leer el encabezado `Content-Disposition` para el nombre sugerido y descargarla. El backend entrega:

- CSV: `text/csv; charset=utf-8`
- Excel: `application/vnd.openxmlformats-officedocument.spreadsheetml.sheet`

La exportación contiene las mismas columnas de la tabla de detalle: solicitud, empleado, legajo, sector, fecha, horario, duración, compensación, estados de aprobación, cumplida, liquidada y aprobadores. No incluye la paginación ni el orden elegido en `/detalle`; aplica los filtros y exporta el conjunto completo.

Hay un máximo de `100000` registros. Antes de habilitar la acción, recomendar filtros acotados; si se excede, la API responderá `400`.

---

## Carga recomendada del tablero

1. Al entrar, construir los filtros iniciales y solicitar en paralelo `/resumen`, los endpoints de gráficos y `/detalle`.
2. Mostrar indicadores y gráficos con su propio estado de carga; un gráfico no debe bloquear el resto del tablero.
3. Al aplicar o limpiar filtros, cancelar las solicitudes anteriores si el cliente HTTP lo permite y volver a consultar todos los recursos con la misma query serializada.
4. Mantener `pagina=1` cuando cambie cualquier filtro, orden o tamaño de página.
5. Cargar las fichas `/empleados/{id}` y `/sectores/{id}` solo al abrir su vista, panel o navegación correspondiente.
6. No inventar categorías sin respuesta del servidor: los gráficos deben manejar arrays vacíos y estados ausentes.

---

## Errores esperados

Los errores controlados usan `ProblemDetails`:

```ts
type ProblemDetails = {
  status?: number;
  title?: string;
  detail?: string;
};
```

| Estado | Situación | Tratamiento de UI |
| --- | --- | --- |
| `400` | Filtros inválidos, límite/paginación inválidos o exportación mayor a 100000 filas. | Mostrar `detail` junto a los filtros o como notificación. |
| `401` | Token ausente, inválido o vencido. | Borrar sesión y redirigir al login. |
| `403` | Usuario sin rol permitido. | Mostrar acceso no autorizado. |
| `404` | No existe el empleado o sector solicitado. | Mostrar recurso no encontrado y volver al listado. |
| `500` | Error inesperado. | Mostrar error genérico con reintento. |

## Cliente API sugerido

```ts
const BASE = "/api/reportes";

export function getResumen(params: Record<string, unknown>) {
  return apiFetchJson<ReporteResumen>(`${BASE}/resumen?${toQueryString(params)}`);
}

export function getDetalle(params: Record<string, unknown>) {
  return apiFetchJson<DetallePaginado>(`${BASE}/detalle?${toQueryString(params)}`);
}

export async function exportarDetalle(params: Record<string, unknown>) {
  return apiFetchBlob(`${BASE}/exportar?${toQueryString(params)}`);
}
```

`toQueryString` debe omitir valores vacíos y serializar los booleanos como `true` o `false`. Para la exportación, no usar el helper que presupone JSON.
