using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Init : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Roles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Roles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Sectores",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EliminadoLogicamente = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sectores", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Usuarios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NombreUsuario = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Apellido = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ImagenPerfilUrl = table.Column<string>(type: "nvarchar(2048)", maxLength: 2048, nullable: true),
                    PasswordHash = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                    Legajo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SectorId = table.Column<int>(type: "int", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EliminadoLogicamente = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Usuarios", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Usuarios_Sectores_SectorId",
                        column: x => x.SectorId,
                        principalTable: "Sectores",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Auditorias",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<int>(type: "int", nullable: true),
                    Accion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Entidad = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EntidadId = table.Column<int>(type: "int", nullable: true),
                    DatosAnteriores = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DatosNuevos = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FechaHoraUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DireccionIp = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    UserAgent = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    Resultado = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    DetalleError = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Auditorias", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Auditorias_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Notificaciones",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioDestinatarioId = table.Column<int>(type: "int", nullable: false),
                    Tipo = table.Column<int>(type: "int", nullable: false),
                    Titulo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Mensaje = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    EntidadRelacionada = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    EntidadRelacionadaId = table.Column<int>(type: "int", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaLectura = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaArchivado = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notificaciones", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Notificaciones_Usuarios_UsuarioDestinatarioId",
                        column: x => x.UsuarioDestinatarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SolicitudesHorasExtras",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmpleadoId = table.Column<int>(type: "int", nullable: false),
                    SectorId = table.Column<int>(type: "int", nullable: false),
                    JefeSectorAprobadorId = table.Column<int>(type: "int", nullable: true),
                    EstadoAprobacionJefeSector = table.Column<int>(type: "int", nullable: false),
                    FechaAprobacionJefeSector = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MotivoRechazoJefeSector = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    UsuarioRrhhAprobadorId = table.Column<int>(type: "int", nullable: true),
                    EstadoAprobacionRrhh = table.Column<int>(type: "int", nullable: false),
                    FechaAprobacionRrhh = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MotivoRechazoRrhh = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    HoraEntrada = table.Column<TimeOnly>(type: "time", nullable: false),
                    HoraSalida = table.Column<TimeOnly>(type: "time", nullable: false),
                    CantidadMinutos = table.Column<int>(type: "int", nullable: false),
                    DescripcionTareas = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    TipoCompensacion = table.Column<int>(type: "int", nullable: false),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    ObservacionesEmpleado = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    FechaSolicitud = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaCancelacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CanceladoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    MotivoCancelacion = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    HoraEntradaReal = table.Column<TimeOnly>(type: "time", nullable: true),
                    HoraSalidaReal = table.Column<TimeOnly>(type: "time", nullable: true),
                    CantidadMinutosReal = table.Column<int>(type: "int", nullable: true),
                    FechaCumplimiento = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CumplimientoConfirmadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SolicitudesHorasExtras", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SolicitudesHorasExtras_Sectores_SectorId",
                        column: x => x.SectorId,
                        principalTable: "Sectores",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SolicitudesHorasExtras_Usuarios_CanceladoPorUsuarioId",
                        column: x => x.CanceladoPorUsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SolicitudesHorasExtras_Usuarios_CumplimientoConfirmadoPorUsuarioId",
                        column: x => x.CumplimientoConfirmadoPorUsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SolicitudesHorasExtras_Usuarios_EmpleadoId",
                        column: x => x.EmpleadoId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SolicitudesHorasExtras_Usuarios_JefeSectorAprobadorId",
                        column: x => x.JefeSectorAprobadorId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SolicitudesHorasExtras_Usuarios_UsuarioRrhhAprobadorId",
                        column: x => x.UsuarioRrhhAprobadorId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UsuarioJefes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmpleadoId = table.Column<int>(type: "int", nullable: false),
                    JefeId = table.Column<int>(type: "int", nullable: false),
                    FechaDesde = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaHasta = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsuarioJefes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UsuarioJefes_Usuarios_EmpleadoId",
                        column: x => x.EmpleadoId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UsuarioJefes_Usuarios_JefeId",
                        column: x => x.JefeId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UsuarioRoles",
                columns: table => new
                {
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    RolId = table.Column<int>(type: "int", nullable: false),
                    FechaAsignacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AsignadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsuarioRoles", x => new { x.UsuarioId, x.RolId });
                    table.ForeignKey(
                        name: "FK_UsuarioRoles_Roles_RolId",
                        column: x => x.RolId,
                        principalTable: "Roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UsuarioRoles_Usuarios_AsignadoPorUsuarioId",
                        column: x => x.AsignadoPorUsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UsuarioRoles_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HistorialSolicitudesHorasExtras",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SolicitudHoraExtraId = table.Column<int>(type: "int", nullable: false),
                    EstadoAnterior = table.Column<int>(type: "int", nullable: true),
                    EstadoNuevo = table.Column<int>(type: "int", nullable: false),
                    Accion = table.Column<int>(type: "int", nullable: false),
                    RealizadoPorUsuarioId = table.Column<int>(type: "int", nullable: false),
                    FechaHora = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Comentario = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HistorialSolicitudesHorasExtras", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HistorialSolicitudesHorasExtras_SolicitudesHorasExtras_SolicitudHoraExtraId",
                        column: x => x.SolicitudHoraExtraId,
                        principalTable: "SolicitudesHorasExtras",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_HistorialSolicitudesHorasExtras_Usuarios_RealizadoPorUsuarioId",
                        column: x => x.RealizadoPorUsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LiquidacionesHorasExtras",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SolicitudHoraExtraId = table.Column<int>(type: "int", nullable: false),
                    EmpleadoId = table.Column<int>(type: "int", nullable: false),
                    Periodo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CantidadMinutos = table.Column<int>(type: "int", nullable: false),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    FechaProcesamiento = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ProcesadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Observaciones = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: false),
                    FechaAnulacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AnuladoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    MotivoAnulacion = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LiquidacionesHorasExtras", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LiquidacionesHorasExtras_SolicitudesHorasExtras_SolicitudHoraExtraId",
                        column: x => x.SolicitudHoraExtraId,
                        principalTable: "SolicitudesHorasExtras",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LiquidacionesHorasExtras_Usuarios_AnuladoPorUsuarioId",
                        column: x => x.AnuladoPorUsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LiquidacionesHorasExtras_Usuarios_CreadoPorUsuarioId",
                        column: x => x.CreadoPorUsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LiquidacionesHorasExtras_Usuarios_EmpleadoId",
                        column: x => x.EmpleadoId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LiquidacionesHorasExtras_Usuarios_ProcesadoPorUsuarioId",
                        column: x => x.ProcesadoPorUsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HistorialSolicitudesUsoHorasCompensatorias",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SolicitudUsoHorasCompensatoriasId = table.Column<int>(type: "int", nullable: false),
                    EstadoAnterior = table.Column<int>(type: "int", nullable: true),
                    EstadoNuevo = table.Column<int>(type: "int", nullable: false),
                    Accion = table.Column<int>(type: "int", nullable: false),
                    RealizadoPorUsuarioId = table.Column<int>(type: "int", nullable: false),
                    FechaHora = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Comentario = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HistorialSolicitudesUsoHorasCompensatorias", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HistorialSolicitudesUsoHorasCompensatorias_Usuarios_RealizadoPorUsuarioId",
                        column: x => x.RealizadoPorUsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MovimientosBancoHoras",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmpleadoId = table.Column<int>(type: "int", nullable: false),
                    SolicitudHoraExtraId = table.Column<int>(type: "int", nullable: true),
                    SolicitudUsoHorasCompensatoriasId = table.Column<int>(type: "int", nullable: true),
                    TipoMovimiento = table.Column<int>(type: "int", nullable: false),
                    CantidadMinutos = table.Column<int>(type: "int", nullable: false),
                    FechaMovimiento = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Motivo = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Observaciones = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Anulado = table.Column<bool>(type: "bit", nullable: false),
                    AnuladoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaAnulacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MotivoAnulacion = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    MovimientoRelacionadoId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MovimientosBancoHoras", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MovimientosBancoHoras_MovimientosBancoHoras_MovimientoRelacionadoId",
                        column: x => x.MovimientoRelacionadoId,
                        principalTable: "MovimientosBancoHoras",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MovimientosBancoHoras_SolicitudesHorasExtras_SolicitudHoraExtraId",
                        column: x => x.SolicitudHoraExtraId,
                        principalTable: "SolicitudesHorasExtras",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MovimientosBancoHoras_Usuarios_AnuladoPorUsuarioId",
                        column: x => x.AnuladoPorUsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MovimientosBancoHoras_Usuarios_CreadoPorUsuarioId",
                        column: x => x.CreadoPorUsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MovimientosBancoHoras_Usuarios_EmpleadoId",
                        column: x => x.EmpleadoId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SolicitudesUsoHorasCompensatorias",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmpleadoId = table.Column<int>(type: "int", nullable: false),
                    SectorId = table.Column<int>(type: "int", nullable: false),
                    JefeResponsableId = table.Column<int>(type: "int", nullable: true),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    HoraDesde = table.Column<TimeOnly>(type: "time", nullable: false),
                    HoraHasta = table.Column<TimeOnly>(type: "time", nullable: false),
                    CantidadMinutos = table.Column<int>(type: "int", nullable: false),
                    Motivo = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    ObservacionesEmpleado = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    FechaSolicitud = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaResolucion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ResueltoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    MotivoRechazo = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    FechaCancelacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CanceladoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    MotivoCancelacion = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    MovimientoBancoHorasId = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SolicitudesUsoHorasCompensatorias", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SolicitudesUsoHorasCompensatorias_MovimientosBancoHoras_MovimientoBancoHorasId",
                        column: x => x.MovimientoBancoHorasId,
                        principalTable: "MovimientosBancoHoras",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SolicitudesUsoHorasCompensatorias_Sectores_SectorId",
                        column: x => x.SectorId,
                        principalTable: "Sectores",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SolicitudesUsoHorasCompensatorias_Usuarios_CanceladoPorUsuarioId",
                        column: x => x.CanceladoPorUsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SolicitudesUsoHorasCompensatorias_Usuarios_EmpleadoId",
                        column: x => x.EmpleadoId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SolicitudesUsoHorasCompensatorias_Usuarios_JefeResponsableId",
                        column: x => x.JefeResponsableId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SolicitudesUsoHorasCompensatorias_Usuarios_ResueltoPorUsuarioId",
                        column: x => x.ResueltoPorUsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Roles",
                columns: new[] { "Id", "Activo", "Nombre" },
                values: new object[,]
                {
                    { 1, true, "Administrador" },
                    { 2, true, "Jefe" },
                    { 3, true, "Empleado" },
                    { 4, true, "RecursosHumanos" }
                });

            migrationBuilder.InsertData(
                table: "Sectores",
                columns: new[] { "Id", "Activo", "EliminadoLogicamente", "FechaCreacion", "FechaModificacion", "Nombre" },
                values: new object[,]
                {
                    { 1, true, false, new DateTime(2026, 7, 14, 0, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 7, 14, 0, 0, 0, 0, DateTimeKind.Utc), "Administracion" },
                    { 2, true, false, new DateTime(2026, 7, 14, 0, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 7, 14, 0, 0, 0, 0, DateTimeKind.Utc), "Recursos Humanos" },
                    { 3, true, false, new DateTime(2026, 7, 14, 0, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 7, 14, 0, 0, 0, 0, DateTimeKind.Utc), "Operaciones" },
                    { 4, true, false, new DateTime(2026, 7, 14, 0, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 7, 14, 0, 0, 0, 0, DateTimeKind.Utc), "Sistemas" }
                });

            migrationBuilder.InsertData(
                table: "Usuarios",
                columns: new[] { "Id", "Activo", "Apellido", "EliminadoLogicamente", "FechaCreacion", "FechaModificacion", "ImagenPerfilUrl", "Legajo", "Nombre", "NombreUsuario", "PasswordHash", "SectorId" },
                values: new object[] { 1, true, "Admin", false, new DateTime(2026, 7, 14, 0, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 7, 14, 0, 0, 0, 0, DateTimeKind.Utc), null, "1", "Admin", "admin", "PBKDF2$100000$VGVtcGxhdGVTZWVkU2FsdCE=$JESyJ2q85Exg0YG7GIDEVNhTGC7Umk7M0a6a/UhDUjU=", null });

            migrationBuilder.InsertData(
                table: "UsuarioRoles",
                columns: new[] { "RolId", "UsuarioId", "Activo", "AsignadoPorUsuarioId", "FechaAsignacion" },
                values: new object[] { 1, 1, true, null, new DateTime(2026, 7, 14, 0, 0, 0, 0, DateTimeKind.Utc) });

            migrationBuilder.CreateIndex(
                name: "IX_Auditorias_Accion",
                table: "Auditorias",
                column: "Accion");

            migrationBuilder.CreateIndex(
                name: "IX_Auditorias_DireccionIp",
                table: "Auditorias",
                column: "DireccionIp");

            migrationBuilder.CreateIndex(
                name: "IX_Auditorias_Entidad_EntidadId_FechaHoraUtc",
                table: "Auditorias",
                columns: new[] { "Entidad", "EntidadId", "FechaHoraUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Auditorias_FechaHoraUtc",
                table: "Auditorias",
                column: "FechaHoraUtc");

            migrationBuilder.CreateIndex(
                name: "IX_Auditorias_Resultado_FechaHoraUtc",
                table: "Auditorias",
                columns: new[] { "Resultado", "FechaHoraUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Auditorias_UsuarioId_FechaHoraUtc",
                table: "Auditorias",
                columns: new[] { "UsuarioId", "FechaHoraUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_HistorialSolicitudesHorasExtras_Accion",
                table: "HistorialSolicitudesHorasExtras",
                column: "Accion");

            migrationBuilder.CreateIndex(
                name: "IX_HistorialSolicitudesHorasExtras_EstadoAnterior",
                table: "HistorialSolicitudesHorasExtras",
                column: "EstadoAnterior");

            migrationBuilder.CreateIndex(
                name: "IX_HistorialSolicitudesHorasExtras_EstadoNuevo",
                table: "HistorialSolicitudesHorasExtras",
                column: "EstadoNuevo");

            migrationBuilder.CreateIndex(
                name: "IX_HistorialSolicitudesHorasExtras_RealizadoPorUsuarioId_FechaHora",
                table: "HistorialSolicitudesHorasExtras",
                columns: new[] { "RealizadoPorUsuarioId", "FechaHora" });

            migrationBuilder.CreateIndex(
                name: "IX_HistorialSolicitudesHorasExtras_SolicitudHoraExtraId_FechaHora",
                table: "HistorialSolicitudesHorasExtras",
                columns: new[] { "SolicitudHoraExtraId", "FechaHora" });

            migrationBuilder.CreateIndex(
                name: "IX_HistorialSolicitudesUsoHorasCompensatorias_Accion",
                table: "HistorialSolicitudesUsoHorasCompensatorias",
                column: "Accion");

            migrationBuilder.CreateIndex(
                name: "IX_HistorialSolicitudesUsoHorasCompensatorias_EstadoAnterior",
                table: "HistorialSolicitudesUsoHorasCompensatorias",
                column: "EstadoAnterior");

            migrationBuilder.CreateIndex(
                name: "IX_HistorialSolicitudesUsoHorasCompensatorias_EstadoNuevo",
                table: "HistorialSolicitudesUsoHorasCompensatorias",
                column: "EstadoNuevo");

            migrationBuilder.CreateIndex(
                name: "IX_HistorialSolicitudesUsoHorasCompensatorias_RealizadoPorUsuarioId_FechaHora",
                table: "HistorialSolicitudesUsoHorasCompensatorias",
                columns: new[] { "RealizadoPorUsuarioId", "FechaHora" });

            migrationBuilder.CreateIndex(
                name: "IX_HistorialSolicitudesUsoHorasCompensatorias_SolicitudUsoHorasCompensatoriasId_FechaHora",
                table: "HistorialSolicitudesUsoHorasCompensatorias",
                columns: new[] { "SolicitudUsoHorasCompensatoriasId", "FechaHora" });

            migrationBuilder.CreateIndex(
                name: "IX_LiquidacionesHorasExtras_AnuladoPorUsuarioId",
                table: "LiquidacionesHorasExtras",
                column: "AnuladoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_LiquidacionesHorasExtras_CreadoPorUsuarioId",
                table: "LiquidacionesHorasExtras",
                column: "CreadoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_LiquidacionesHorasExtras_EmpleadoId_Periodo",
                table: "LiquidacionesHorasExtras",
                columns: new[] { "EmpleadoId", "Periodo" });

            migrationBuilder.CreateIndex(
                name: "IX_LiquidacionesHorasExtras_Estado_FechaProcesamiento",
                table: "LiquidacionesHorasExtras",
                columns: new[] { "Estado", "FechaProcesamiento" });

            migrationBuilder.CreateIndex(
                name: "IX_LiquidacionesHorasExtras_Periodo_Estado",
                table: "LiquidacionesHorasExtras",
                columns: new[] { "Periodo", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_LiquidacionesHorasExtras_ProcesadoPorUsuarioId",
                table: "LiquidacionesHorasExtras",
                column: "ProcesadoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_LiquidacionesHorasExtras_SolicitudHoraExtraId",
                table: "LiquidacionesHorasExtras",
                column: "SolicitudHoraExtraId",
                unique: true,
                filter: "[Estado] <> 3");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosBancoHoras_Anulado",
                table: "MovimientosBancoHoras",
                column: "Anulado");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosBancoHoras_AnuladoPorUsuarioId",
                table: "MovimientosBancoHoras",
                column: "AnuladoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosBancoHoras_CreadoPorUsuarioId",
                table: "MovimientosBancoHoras",
                column: "CreadoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosBancoHoras_EmpleadoId_FechaMovimiento",
                table: "MovimientosBancoHoras",
                columns: new[] { "EmpleadoId", "FechaMovimiento" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosBancoHoras_MovimientoRelacionadoId",
                table: "MovimientosBancoHoras",
                column: "MovimientoRelacionadoId",
                unique: true,
                filter: "[MovimientoRelacionadoId] IS NOT NULL AND [TipoMovimiento] = 5 AND [Anulado] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosBancoHoras_SolicitudHoraExtraId",
                table: "MovimientosBancoHoras",
                column: "SolicitudHoraExtraId");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosBancoHoras_SolicitudHoraExtraId_TipoMovimiento",
                table: "MovimientosBancoHoras",
                columns: new[] { "SolicitudHoraExtraId", "TipoMovimiento" },
                unique: true,
                filter: "[SolicitudHoraExtraId] IS NOT NULL AND [TipoMovimiento] = 1 AND [Anulado] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosBancoHoras_SolicitudUsoHorasCompensatoriasId",
                table: "MovimientosBancoHoras",
                column: "SolicitudUsoHorasCompensatoriasId",
                unique: true,
                filter: "[SolicitudUsoHorasCompensatoriasId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosBancoHoras_SolicitudUsoHorasCompensatoriasId_TipoMovimiento",
                table: "MovimientosBancoHoras",
                columns: new[] { "SolicitudUsoHorasCompensatoriasId", "TipoMovimiento" },
                unique: true,
                filter: "[SolicitudUsoHorasCompensatoriasId] IS NOT NULL AND [TipoMovimiento] = 2 AND [Anulado] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientosBancoHoras_TipoMovimiento",
                table: "MovimientosBancoHoras",
                column: "TipoMovimiento");

            migrationBuilder.CreateIndex(
                name: "IX_Notificaciones_EntidadRelacionada_EntidadRelacionadaId",
                table: "Notificaciones",
                columns: new[] { "EntidadRelacionada", "EntidadRelacionadaId" });

            migrationBuilder.CreateIndex(
                name: "IX_Notificaciones_Tipo",
                table: "Notificaciones",
                column: "Tipo");

            migrationBuilder.CreateIndex(
                name: "IX_Notificaciones_UsuarioDestinatarioId_FechaArchivado_FechaCreacion",
                table: "Notificaciones",
                columns: new[] { "UsuarioDestinatarioId", "FechaArchivado", "FechaCreacion" });

            migrationBuilder.CreateIndex(
                name: "IX_Notificaciones_UsuarioDestinatarioId_FechaLectura",
                table: "Notificaciones",
                columns: new[] { "UsuarioDestinatarioId", "FechaLectura" });

            migrationBuilder.CreateIndex(
                name: "IX_Roles_Nombre",
                table: "Roles",
                column: "Nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Sectores_Nombre",
                table: "Sectores",
                column: "Nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesHorasExtras_CanceladoPorUsuarioId",
                table: "SolicitudesHorasExtras",
                column: "CanceladoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesHorasExtras_CumplimientoConfirmadoPorUsuarioId",
                table: "SolicitudesHorasExtras",
                column: "CumplimientoConfirmadoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesHorasExtras_EmpleadoId_Fecha_Estado",
                table: "SolicitudesHorasExtras",
                columns: new[] { "EmpleadoId", "Fecha", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesHorasExtras_JefeSectorAprobadorId_FechaAprobacionJefeSector",
                table: "SolicitudesHorasExtras",
                columns: new[] { "JefeSectorAprobadorId", "FechaAprobacionJefeSector" });

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesHorasExtras_SectorId_Estado",
                table: "SolicitudesHorasExtras",
                columns: new[] { "SectorId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesHorasExtras_UsuarioRrhhAprobadorId_FechaAprobacionRrhh",
                table: "SolicitudesHorasExtras",
                columns: new[] { "UsuarioRrhhAprobadorId", "FechaAprobacionRrhh" });

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesUsoHorasCompensatorias_CanceladoPorUsuarioId",
                table: "SolicitudesUsoHorasCompensatorias",
                column: "CanceladoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesUsoHorasCompensatorias_EmpleadoId_Fecha_Estado",
                table: "SolicitudesUsoHorasCompensatorias",
                columns: new[] { "EmpleadoId", "Fecha", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesUsoHorasCompensatorias_JefeResponsableId",
                table: "SolicitudesUsoHorasCompensatorias",
                column: "JefeResponsableId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesUsoHorasCompensatorias_MovimientoBancoHorasId",
                table: "SolicitudesUsoHorasCompensatorias",
                column: "MovimientoBancoHorasId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesUsoHorasCompensatorias_ResueltoPorUsuarioId",
                table: "SolicitudesUsoHorasCompensatorias",
                column: "ResueltoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesUsoHorasCompensatorias_SectorId_Estado",
                table: "SolicitudesUsoHorasCompensatorias",
                columns: new[] { "SectorId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioJefes_EmpleadoId_JefeId_Activo",
                table: "UsuarioJefes",
                columns: new[] { "EmpleadoId", "JefeId", "Activo" });

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioJefes_JefeId",
                table: "UsuarioJefes",
                column: "JefeId");

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioRoles_AsignadoPorUsuarioId",
                table: "UsuarioRoles",
                column: "AsignadoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioRoles_RolId",
                table: "UsuarioRoles",
                column: "RolId");

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioRoles_UsuarioId",
                table: "UsuarioRoles",
                column: "UsuarioId",
                unique: true,
                filter: "[Activo] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_Legajo",
                table: "Usuarios",
                column: "Legajo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_NombreUsuario",
                table: "Usuarios",
                column: "NombreUsuario",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_SectorId",
                table: "Usuarios",
                column: "SectorId");

            migrationBuilder.AddForeignKey(
                name: "FK_HistorialSolicitudesUsoHorasCompensatorias_SolicitudesUsoHorasCompensatorias_SolicitudUsoHorasCompensatoriasId",
                table: "HistorialSolicitudesUsoHorasCompensatorias",
                column: "SolicitudUsoHorasCompensatoriasId",
                principalTable: "SolicitudesUsoHorasCompensatorias",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_MovimientosBancoHoras_SolicitudesUsoHorasCompensatorias_SolicitudUsoHorasCompensatoriasId",
                table: "MovimientosBancoHoras",
                column: "SolicitudUsoHorasCompensatoriasId",
                principalTable: "SolicitudesUsoHorasCompensatorias",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MovimientosBancoHoras_Usuarios_AnuladoPorUsuarioId",
                table: "MovimientosBancoHoras");

            migrationBuilder.DropForeignKey(
                name: "FK_MovimientosBancoHoras_Usuarios_CreadoPorUsuarioId",
                table: "MovimientosBancoHoras");

            migrationBuilder.DropForeignKey(
                name: "FK_MovimientosBancoHoras_Usuarios_EmpleadoId",
                table: "MovimientosBancoHoras");

            migrationBuilder.DropForeignKey(
                name: "FK_SolicitudesHorasExtras_Usuarios_CanceladoPorUsuarioId",
                table: "SolicitudesHorasExtras");

            migrationBuilder.DropForeignKey(
                name: "FK_SolicitudesHorasExtras_Usuarios_CumplimientoConfirmadoPorUsuarioId",
                table: "SolicitudesHorasExtras");

            migrationBuilder.DropForeignKey(
                name: "FK_SolicitudesHorasExtras_Usuarios_EmpleadoId",
                table: "SolicitudesHorasExtras");

            migrationBuilder.DropForeignKey(
                name: "FK_SolicitudesHorasExtras_Usuarios_JefeSectorAprobadorId",
                table: "SolicitudesHorasExtras");

            migrationBuilder.DropForeignKey(
                name: "FK_SolicitudesHorasExtras_Usuarios_UsuarioRrhhAprobadorId",
                table: "SolicitudesHorasExtras");

            migrationBuilder.DropForeignKey(
                name: "FK_SolicitudesUsoHorasCompensatorias_Usuarios_CanceladoPorUsuarioId",
                table: "SolicitudesUsoHorasCompensatorias");

            migrationBuilder.DropForeignKey(
                name: "FK_SolicitudesUsoHorasCompensatorias_Usuarios_EmpleadoId",
                table: "SolicitudesUsoHorasCompensatorias");

            migrationBuilder.DropForeignKey(
                name: "FK_SolicitudesUsoHorasCompensatorias_Usuarios_JefeResponsableId",
                table: "SolicitudesUsoHorasCompensatorias");

            migrationBuilder.DropForeignKey(
                name: "FK_SolicitudesUsoHorasCompensatorias_Usuarios_ResueltoPorUsuarioId",
                table: "SolicitudesUsoHorasCompensatorias");

            migrationBuilder.DropForeignKey(
                name: "FK_MovimientosBancoHoras_SolicitudesHorasExtras_SolicitudHoraExtraId",
                table: "MovimientosBancoHoras");

            migrationBuilder.DropForeignKey(
                name: "FK_MovimientosBancoHoras_SolicitudesUsoHorasCompensatorias_SolicitudUsoHorasCompensatoriasId",
                table: "MovimientosBancoHoras");

            migrationBuilder.DropTable(
                name: "Auditorias");

            migrationBuilder.DropTable(
                name: "HistorialSolicitudesHorasExtras");

            migrationBuilder.DropTable(
                name: "HistorialSolicitudesUsoHorasCompensatorias");

            migrationBuilder.DropTable(
                name: "LiquidacionesHorasExtras");

            migrationBuilder.DropTable(
                name: "Notificaciones");

            migrationBuilder.DropTable(
                name: "UsuarioJefes");

            migrationBuilder.DropTable(
                name: "UsuarioRoles");

            migrationBuilder.DropTable(
                name: "Roles");

            migrationBuilder.DropTable(
                name: "Usuarios");

            migrationBuilder.DropTable(
                name: "SolicitudesHorasExtras");

            migrationBuilder.DropTable(
                name: "SolicitudesUsoHorasCompensatorias");

            migrationBuilder.DropTable(
                name: "MovimientosBancoHoras");

            migrationBuilder.DropTable(
                name: "Sectores");
        }
    }
}
