# Historial de solicitudes de horas extras - instrucciones para frontend

## Objetivo

Este módulo muestra los eventos registrados sobre solicitudes de horas extras. Es distinto de la auditoría técnica global documentada en `14_AUDITORIA_FRONTEND.md`.

## Base API y autenticación

Todas las rutas requieren:

```http
Authorization: Bearer {token}
```

Base:

```text
/api/solicitudes-horas-extras
```

Los enums se envían y reciben como números. Mostrar labels en la UI, nunca los valores numéricos.

## Tipo de respuesta

```ts
export type HistorialSolicitudHoraExtra = {
  id: number;
  solicitudHoraExtraId: number;
  empleadoId: number;
  empleado: string;
  estadoAnterior?: 1 | 2 | 3 | 4 | 5 | 6 | null;
  estadoNuevo: 1 | 2 | 3 | 4 | 5 | 6;
  accion: 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12;
  realizadoPorUsuarioId: number;
  realizadoPorUsuario: string;
  fechaHora: string;
  comentario?: string | null;
};
```

Acciones de historial: `1` Creada, `2` Modificada, `3` Aprobada por jefe, `4` Rechazada por jefe, `5` Enviada a RRHH, `6` Aprobada por RRHH, `7` Rechazada por RRHH, `8` Cancelada por empleado, `9` Cancelada por administrador, `10` Marcada como cumplida, `11` Horario real modificado y `12` Cancelada por RRHH.

`fechaHora` es un `DateTime`; convertirlo a la zona local solo al presentarlo.

## Endpoints

| Método | Ruta | Acceso | Uso |
| --- | --- | --- | --- |
| `GET` | `/api/solicitudes-horas-extras/{id}/historial` | Usuario con acceso a la solicitud | Historial de una solicitud |
| `GET` | `/api/solicitudes-horas-extras/historial` | `Administrador` o `RecursosHumanos` | Búsqueda global |

Para el historial individual pueden acceder el empleado dueño, un `Jefe` con empleados asignados, `RecursosHumanos` y `Administrador`. El backend valida el acceso.

Filtros de la búsqueda global:

- `empleadoId`
- `realizadoPorUsuarioId`
- `fechaDesde` y `fechaHasta` en formato `YYYY-MM-DD`
- `accion`
- `estadoAnterior`
- `estadoNuevo`

No enviar filtros vacíos, `null` ni `undefined`. La respuesta es un array sin paginación.

## UI mínima

- Incluir una línea de tiempo o tabla, ordenada por `fechaHora` descendente.
- En el detalle de una solicitud usar primero el campo `historial` ya incluido en la respuesta; refrescarlo con el endpoint individual si fuera necesario.
- Mostrar la búsqueda global solo a `Administrador` o `RecursosHumanos`.
- Aplicar labels a estado anterior, estado nuevo y acción; mostrar `comentario` solo si existe.
- Ante `401`, limpiar la sesión; ante `403` o `404`, mostrar acceso o recurso no disponible.

## Cliente API sugerido

```ts
const BASE = "/api/solicitudes-horas-extras";

export function getHistorialSolicitud(id: number) {
  return apiFetchJson<HistorialSolicitudHoraExtra[]>(`${BASE}/${id}/historial`);
}

export function buscarHistorial(params: Record<string, unknown>) {
  return apiFetchJson<HistorialSolicitudHoraExtra[]>(
    `${BASE}/historial?${toQueryString(params)}`
  );
}
```
