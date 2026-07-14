# Usuarios, autenticación, roles, sectores y jefes

## Objetivo

Este módulo administrará el acceso al sistema, los datos básicos de los usuarios, sus roles, el sector al que pertenecen y la relación entre empleados y jefes.

## Entidades

### Usuario

Datos necesarios:

- Id.
- NombreUsuario.
- Nombre.
- Apellido.
- PasswordHash.
- Legajo.
- SectorId.
- Activo.
- FechaCreacion.
- FechaModificacion.
- EliminadoLogicamente.
- RowVersion.

Reglas:

- El nombre de usuario no puede repetirse.
- El legajo no puede repetirse.
- Un usuario puede tener más de un rol.
- Un usuario puede ser jefe y administrador al mismo tiempo.
- Un usuario de Recursos Humanos puede administrar liquidaciones y banco de horas.
- Un usuario desactivado no puede iniciar sesión.
- No se deben eliminar usuarios que ya tengan solicitudes, liquidaciones, movimientos o registros de auditoría asociados.

### Rol

Roles iniciales:

- Administrador.
- Jefe.
- Empleado.
- RecursosHumanos.

### UsuarioRol

Relaciona un usuario con uno o más roles.

Datos necesarios:

- UsuarioId.
- RolId.
- FechaAsignacion.
- AsignadoPorUsuarioId.
- Activo.

### Sector

Datos necesarios:

- Id.
- Nombre.
- Activo.
- FechaCreacion.
- FechaModificacion.
- EliminadoLogicamente.

Reglas:

- El nombre del sector no puede repetirse.
- Un sector puede tener uno o más jefes.
- Un jefe debe pertenecer al mismo sector que los empleados que supervisa.

### UsuarioJefe

Relaciona a un empleado con uno o más jefes.

Datos necesarios:

- Id.
- EmpleadoId.
- JefeId.
- FechaDesde.
- FechaHasta.
- Activo.

Reglas:

- La asignación no debe cargarse manualmente para cada empleado.
- Cuando se asigna un sector a un empleado, el sistema debe relacionarlo automáticamente con todos los usuarios activos de ese sector que tengan rol de Jefe.
- Cuando se agrega un nuevo jefe a un sector, debe quedar asociado automáticamente a los empleados activos de ese sector.
- Cuando un usuario deja de ser jefe o cambia de sector, las relaciones activas correspondientes deben finalizarse.
- Un usuario no puede ser jefe de sí mismo.
- Debe conservarse el historial de asignaciones.

## Endpoints de autenticación

### Iniciar sesión

Permite ingresar con nombre de usuario y contraseña.

Debe devolver:

- Identificación del usuario.
- Nombre y apellido.
- Roles.
- Sector.
- Información necesaria para mantener la sesión.

### Consultar usuario autenticado

Devuelve los datos principales del usuario que tiene una sesión activa.

### Cambiar contraseña propia

Permite al usuario modificar su contraseña ingresando la contraseña actual y la nueva.

### Restablecer contraseña por administrador

Permite al administrador asignar una nueva contraseña a un usuario.

## Endpoints de usuarios

### Crear usuario

Permite crear un usuario, asignarle un sector y uno o más roles.

Al asignar un sector, deben generarse automáticamente sus relaciones con los jefes activos de ese sector.

### Listar usuarios

Debe permitir filtrar por:

- Nombre.
- Apellido.
- Legajo.
- Nombre de usuario.
- Sector.
- Rol.
- Estado activo o inactivo.

### Consultar usuario por Id

Devuelve los datos generales, roles, sector y jefes asignados.

### Modificar usuario

Permite actualizar:

- Nombre.
- Apellido.
- Nombre de usuario.
- Legajo.
- Sector.
- Roles.
- Estado.

Si cambia el sector, deben finalizarse las relaciones anteriores con jefes y generarse las nuevas automáticamente.

### Activar o desactivar usuario

Permite impedir o habilitar su acceso sin eliminar sus datos históricos.

### Consultar jefes de un empleado

Devuelve todos los jefes activos asignados al empleado.

### Consultar empleados de un jefe

Devuelve todos los empleados que el jefe puede supervisar.

## Endpoints de roles

- Listar roles.
- Asignar rol a usuario.
- Quitar rol a usuario.
- Consultar roles de un usuario.

## Endpoints de sectores

- Crear sector.
- Listar sectores.
- Consultar sector por Id.
- Modificar sector.
- Activar o desactivar sector.
- Listar empleados de un sector.
- Listar jefes de un sector.
