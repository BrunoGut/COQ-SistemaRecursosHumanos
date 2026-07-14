---
name: backend-dotnet8-dominio-aplicacion
summary: Reglas para dominio, casos de uso y CQRS simple.
---

# Dominio, Aplicación y CQRS

- Modelar entidades, value objects, enums y reglas de negocio en Domain.
- Proteger invariantes dentro del dominio.
- Evitar entidades anémicas cuando exista comportamiento de negocio real.
- Definir casos de uso en Application.
- Aplicar CQRS simple separando comandos y consultas.
- Utilizar Commands para escribir en la base de datos y Queries para leer de la base de datos.
- Mantener comandos y consultas pequeños y enfocados.
- No incorporar buses, mediadores o eventos si no aportan valor real.
- Usar DTOs para entrada y salida de la aplicación.
- No exponer entidades de dominio directamente desde la API.
- Centralizar validaciones de entrada y reglas de aplicación.
- Diferenciar errores de validación, negocio, autorización y persistencia.
- Mantener cada clase con una única responsabilidad.
