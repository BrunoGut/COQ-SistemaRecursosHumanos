---
name: backend-dotnet8-infraestructura-datos
summary: Reglas de infraestructura, EF Core y SQL Server.
---

# Infraestructura y Datos

- Usar Entity Framework Core con SQL Server.
- Mantener DbContext, configuraciones y migraciones en Infrastructure.
- Configurar entidades mediante Fluent API.
- Evitar lógica de negocio dentro del DbContext.
- Usar índices, claves únicas y restricciones coherentes con las reglas del dominio.
- Evitar consultas N+1 y cargas innecesarias.
- Usar proyecciones para consultas de lectura.
- Aplicar seguimiento solo cuando sea necesario.
- Manejar transacciones cuando una operación incluya varios cambios relacionados.
- Implementar repositorios solo cuando simplifiquen el acceso a datos o protejan el dominio.
- No crear repositorios genéricos sin una necesidad concreta.
- Mantener secretos y cadenas de conexión fuera del código fuente.
- Preparar migraciones compatibles con el entorno de despliegue.
