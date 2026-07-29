# Módulo de Reportes

## Objetivo

El módulo de Reportes permitirá visualizar información consolidada del sistema de horas extras mediante indicadores, tablas y gráficos.

Estará orientado principalmente a usuarios con rol:

- Administrador.
- RecursosHumanos.

El objetivo es facilitar el análisis de:

- Horas extras realizadas.
- Horas pagas.
- Horas compensatorias.
- Solicitudes aprobadas, rechazadas y canceladas.
- Banco de horas.
- Liquidaciones.
- Evolución mensual.
- Distribución por sector.
- Distribución por empleado.

El módulo será únicamente de consulta y análisis. No deberá modificar solicitudes, movimientos, liquidaciones ni saldos.

---

# Acceso al módulo

## Roles autorizados

Inicialmente:

- Administrador.
- RecursosHumanos.

Opcionalmente, se podrá permitir que un jefe consulte únicamente información correspondiente a sus empleados o a su sector.

---

# Filtros generales

Los reportes deberán poder filtrarse por:

- Fecha desde.
- Fecha hasta.
- Año.
- Mes.
- Empleado.
- Legajo.
- Sector.
- Tipo de compensación.
- Estado de solicitud.
- Estado de aprobación del jefe.
- Estado de aprobación de Recursos Humanos.
- Solicitudes cumplidas.
- Solicitudes liquidadas.
- Tipo de movimiento del banco de horas.

Los filtros deben poder combinarse.

Todos los indicadores, tablas y gráficos de la pantalla deberán actualizarse según los filtros aplicados.

---

# Indicadores principales

En la parte superior del módulo se deberán mostrar tarjetas resumen.

## Total de horas extras

Mostrar:

- Total de minutos.
- Total expresado en horas y minutos.
- Cantidad de solicitudes.

## Horas pagas

Mostrar:

- Total de horas pagas cumplidas.
- Cantidad de solicitudes pagas.
- Cantidad pendiente de liquidación.
- Cantidad ya liquidada.

## Horas compensatorias

Mostrar:

- Total de horas compensatorias generadas.
- Cantidad de solicitudes compensatorias cumplidas.

## Solicitudes

Mostrar cantidad de solicitudes:

- Totales.
- Pendientes de aprobación del jefe.
- Pendientes de aprobación de Recursos Humanos.
- Aprobadas.
- Rechazadas.
- Canceladas.
- Cumplidas.

## Banco de horas

Mostrar:

- Saldo total acumulado entre empleados.
- Total de créditos.
- Total de débitos.
- Total de ajustes positivos.
- Total de ajustes negativos.

## Liquidaciones

Mostrar:

- Solicitudes pendientes de liquidación.
- Liquidaciones procesadas.
- Liquidaciones anuladas.
- Total de horas liquidadas en el período.

---

# Gráficos

## Horas extras por mes

Gráfico recomendado:

- Barras.

Debe mostrar la evolución mensual de horas extras y diferenciar:

- Horas pagas.
- Horas compensatorias.

---

## Horas extras por sector

Gráfico recomendado:

- Barras horizontales.

Debe mostrar cuántas horas extras realizó cada sector durante el período seleccionado.

Debe permitir ordenar de mayor a menor.

---

## Horas extras por empleado

Gráfico recomendado:

- Barras horizontales.

Debe mostrar los empleados con mayor cantidad de horas extras.

Se recomienda mostrar inicialmente los 10 empleados con mayor cantidad.

Debe permitir consultar:

- Nombre y apellido.
- Legajo.
- Sector.
- Total de horas.
- Cantidad de solicitudes.

---

## Pagas vs compensatorias

Gráfico recomendado:

- Circular o donut.

Debe mostrar la proporción entre:

- Horas pagas.
- Horas compensatorias.

Además del porcentaje, debe mostrarse la cantidad total de horas de cada tipo.

---

## Solicitudes por estado

Gráfico recomendado:

- Donut o barras.

Debe mostrar:

- Pendiente aprobación jefe.
- Pendiente aprobación RR. HH.
- Aprobada.
- Rechazada.
- Cancelada.
- Cumplida.

---

## Evolución de solicitudes

Gráfico recomendado:

- Líneas.

Debe mostrar la cantidad de solicitudes creadas por período.

Puede visualizarse:

- Por día.
- Por semana.
- Por mes.

La agrupación dependerá del rango de fechas seleccionado.

---

## Aprobadas vs rechazadas

Gráfico recomendado:

- Barras.

Debe comparar:

- Solicitudes aprobadas.
- Solicitudes rechazadas.

Opcionalmente podrá diferenciar:

- Rechazada por jefe de sector.
- Rechazada por Recursos Humanos.

---

## Banco de horas por sector

Gráfico recomendado:

- Barras.

Debe mostrar el saldo total de horas compensatorias agrupado por sector.

---

## Empleados con mayor saldo

Gráfico recomendado:

- Barras horizontales.

Debe mostrar:

- Empleado.
- Legajo.
- Sector.
- Saldo.

---

## Créditos y débitos del banco

Gráfico recomendado:

- Barras agrupadas.

Debe mostrar por período:

- Minutos acreditados.
- Minutos debitados.

---

## Liquidaciones por período

Gráfico recomendado:

- Barras.

Debe mostrar:

- Horas liquidadas.
- Cantidad de liquidaciones.

Agrupadas por:

- Mes.
- Período de liquidación.

---

# Tabla de detalle

Debajo de los gráficos se deberá incluir una tabla con la información utilizada para construir los reportes.

Columnas sugeridas:

- Empleado.
- Legajo.
- Sector.
- Fecha.
- Horario.
- Duración.
- Tipo de compensación.
- Estado.
- Aprobación jefe.
- Aprobación Recursos Humanos.
- Cumplida.
- Liquidada.
- Jefe aprobador.
- Usuario RR. HH. aprobador.

Debe permitir ordenar y filtrar.

También deberá permitir acceder al detalle de la solicitud relacionada.

---

# Reportes específicos

## Reporte por empleado

Debe mostrar:

- Datos del empleado.
- Sector.
- Cantidad de solicitudes.
- Horas totales.
- Horas pagas.
- Horas compensatorias.
- Solicitudes rechazadas.
- Solicitudes canceladas.
- Solicitudes cumplidas.
- Saldo actual del banco.
- Créditos.
- Débitos.
- Horas liquidadas.

Debe permitir seleccionar un período.

---

## Reporte por sector

Debe mostrar:

- Sector.
- Cantidad de empleados.
- Cantidad de solicitudes.
- Total de horas extras.
- Horas pagas.
- Horas compensatorias.
- Horas liquidadas.
- Saldo acumulado del banco.
- Solicitudes aprobadas.
- Solicitudes rechazadas.

---

## Reporte de banco de horas

Debe mostrar por empleado:

- Empleado.
- Legajo.
- Sector.
- Saldo actual.
- Créditos acumulados.
- Débitos acumulados.
- Ajustes.
- Último movimiento.

Debe permitir abrir el historial de movimientos del empleado.

---

## Reporte de liquidaciones

Debe mostrar:

- Período.
- Empleado.
- Legajo.
- Sector.
- Solicitud.
- Cantidad de minutos.
- Cantidad expresada en horas.
- Estado.
- Fecha de procesamiento.
- Procesado por.

---

# Endpoints sugeridos

## Resumen general

Devuelve los indicadores principales del dashboard de reportes según filtros.

Debe incluir:

- Total de horas.
- Total de solicitudes.
- Horas pagas.
- Horas compensatorias.
- Pendientes.
- Aprobadas.
- Rechazadas.
- Canceladas.
- Cumplidas.
- Pendientes de liquidación.
- Liquidadas.

## Horas por período

Devuelve las horas agrupadas por:

- Día.
- Semana.
- Mes.

Debe diferenciar:

- Pagas.
- Compensatorias.

## Horas por sector

Devuelve:

- SectorId.
- Sector.
- Cantidad de solicitudes.
- Cantidad de minutos.

## Horas por empleado

Devuelve:

- EmpleadoId.
- Empleado.
- Legajo.
- Sector.
- Cantidad de solicitudes.
- Cantidad de minutos.

Debe permitir limitar el resultado a los empleados con mayor cantidad.

## Solicitudes por estado

Devuelve la cantidad de solicitudes agrupadas por estado.

## Solicitudes por tipo de compensación

Devuelve:

- Cantidad de solicitudes pagas.
- Cantidad de solicitudes compensatorias.
- Minutos pagos.
- Minutos compensatorios.

## Banco por sector

Devuelve el saldo acumulado del banco de horas agrupado por sector.

## Banco por empleado

Devuelve:

- Empleado.
- Legajo.
- Sector.
- Créditos.
- Débitos.
- Ajustes.
- Saldo.

## Movimientos de banco por período

Devuelve créditos y débitos agrupados por período.

## Liquidaciones por período

Devuelve:

- Período.
- Cantidad de liquidaciones.
- Minutos liquidados.

## Detalle de reporte

Devuelve las solicitudes que cumplen los filtros seleccionados.

Debe utilizarse para la tabla de detalle y exportaciones.

---

# Exportaciones

El módulo deberá permitir exportar los resultados filtrados.

Inicialmente:

- Excel.
- CSV.

Opcionalmente:

- PDF.

La exportación debe respetar los filtros actualmente seleccionados.

---

# Librería de gráficos para React

Se recomienda utilizar **Recharts** para los gráficos del frontend.

Instalación:

```bash
npm install recharts
```

Se utilizará para:

- Barras.
- Barras horizontales.
- Líneas.
- Gráficos circulares.
- Donut.
- Barras agrupadas.
- Tooltips.
- Leyendas.
- Gráficos responsive.

---

# Exportación a Excel

Para exportar a Excel puede utilizarse **SheetJS** o realizar la generación directamente desde el backend.

Si se implementa desde el frontend, la librería deberá utilizarse únicamente para transformar los datos autorizados por el backend en un archivo descargable.

Para este sistema se recomienda que el backend determine qué información puede exportarse y aplique todos los filtros y permisos antes de devolver los datos.

---

# Diseño esperado del frontend

La pantalla principal deberá mantener el estilo actual del sistema.

## Encabezado

- Título: Reportes.
- Descripción.
- Botón Actualizar.
- Botón Exportar.

## Filtros

Tarjeta con:

- Desde.
- Hasta.
- Empleado.
- Sector.
- Tipo.
- Estado.

Botones:

- Filtrar.
- Limpiar.

## Indicadores

Primera fila:

- Horas totales.
- Horas pagas.
- Horas compensatorias.
- Solicitudes.

Segunda fila opcional:

- Pendientes.
- Cumplidas.
- Pendientes de liquidación.
- Saldo banco de horas.

## Gráficos principales

Primera sección:

- Evolución mensual de horas extras.
- Pagas vs compensatorias.

Segunda sección:

- Horas por sector.
- Solicitudes por estado.

Tercera sección:

- Empleados con más horas extras.
- Créditos vs débitos del banco.

## Tabla

Al final:

- Detalle de solicitudes.
- Paginación.
- Acceso al detalle.
- Exportación.

---

# Interacción con los gráficos

Los gráficos deberán:

- Mostrar tooltip al pasar el cursor.
- Mostrar valores legibles.
- Adaptarse al tamaño de pantalla.
- Actualizarse al modificar los filtros.
- Mostrar un estado vacío cuando no existan datos.
- Mostrar un indicador de carga mientras se consultan datos.
- No intentar dibujar gráficos con resultados vacíos.

Opcionalmente:

- Permitir seleccionar una barra o segmento para aplicar un filtro.
- Permitir abrir el detalle relacionado.
- Permitir ocultar o mostrar series mediante la leyenda.

---

# Reglas

- Los reportes no deben modificar información del sistema.
- Todos los cálculos deben utilizar datos reales almacenados.
- Las solicitudes canceladas y rechazadas deben poder incluirse o excluirse según el reporte.
- Las horas trabajadas deben utilizar CantidadMinutosReal cuando exista.
- Cuando no exista CantidadMinutosReal, debe utilizarse CantidadMinutos cuando corresponda al reporte.
- Las solicitudes no cumplidas no deben contabilizarse como horas efectivamente realizadas.
- Las horas compensatorias acreditadas deben corresponder a movimientos vigentes del banco.
- Los movimientos anulados no deben formar parte del saldo.
- Las liquidaciones anuladas no deben contabilizarse como liquidadas.
- Todos los reportes deben respetar los permisos del usuario.
- Recursos Humanos puede consultar información general.
- Un jefe, si se habilita su acceso, solo puede consultar información de su sector o empleados asignados.
- Los datos exportados deben respetar exactamente los mismos permisos y filtros que la pantalla.
- Las fechas deben mostrarse según la zona horaria configurada para la empresa.

---

# Primera versión recomendada

Para evitar desarrollar demasiados reportes desde el inicio, la primera versión puede incluir:

1. Filtros por período, empleado, sector y tipo.
2. Tarjetas con total de horas, horas pagas, horas compensatorias y solicitudes cumplidas.
3. Gráfico de horas extras por mes.
4. Gráfico de horas por sector.
5. Gráfico pagas vs compensatorias.
6. Gráfico de solicitudes por estado.
7. Ranking de empleados con más horas extras.
8. Saldo del banco por empleado.
9. Tabla detallada.
10. Exportación a Excel.

Posteriormente pueden agregarse reportes adicionales sin modificar los módulos existentes.
