---
name: backend-dotnet8-arquitectura
summary: Reglas de arquitectura para backend .NET 8 con Clean Architecture.
---

# Arquitectura Backend .NET 8

- Usar .NET 8 y Clean Architecture.
- Separar el proyecto en Domain, Application, Infrastructure y API.
- Domain no debe depender de ninguna otra capa.
- Application solo puede depender de Domain.
- Infrastructure implementa contratos definidos en Application.
- API configura dependencias y expone los casos de uso.
- Mantener las reglas de negocio fuera de controladores y servicios de infraestructura.
- Aplicar inversión de dependencias mediante interfaces.
- Evitar dependencias circulares.
- Organizar por funcionalidad cuando mejore la legibilidad.
- No agregar abstracciones innecesarias.
- Priorizar soluciones simples, mantenibles y consistentes con el proyecto existente.
