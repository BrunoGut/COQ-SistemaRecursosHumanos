using System.Security.Claims;
using Application.BancoHoras;
using Application.Common.Security;
using Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TemplateAPI.Controllers;

[ApiController]
[Authorize]
[Route("api/banco-horas")]
public sealed class BancoHorasController : ControllerBase
{
    private readonly IBancoHorasService _bancoHoras;

    public BancoHorasController(IBancoHorasService bancoHoras)
    {
        _bancoHoras = bancoHoras;
    }

    /// <summary>
    /// Obtiene el saldo de banco de horas del usuario autenticado.
    /// </summary>
    [HttpGet("mis/saldo")]
    public async Task<ActionResult<BancoHorasSaldoDto>> GetMySaldo(CancellationToken cancellationToken)
    {
        return Ok(await _bancoHoras.GetMySaldoAsync(GetActor(), cancellationToken));
    }

    /// <summary>
    /// Lista los movimientos de banco de horas del usuario autenticado.
    /// </summary>
    [HttpGet("mis/movimientos")]
    public async Task<ActionResult<IReadOnlyCollection<BancoHorasMovimientoListItemDto>>> ListMyMovimientos(
        [FromQuery] DateTime? fechaDesde,
        [FromQuery] DateTime? fechaHasta,
        [FromQuery] TipoMovimientoBancoHoras? tipoMovimiento,
        [FromQuery] int? solicitudHoraExtraId,
        [FromQuery] int? solicitudUsoHorasCompensatoriasId,
        [FromQuery] bool? anulado,
        CancellationToken cancellationToken)
    {
        var filter = new BancoHorasMovimientoFilter(fechaDesde, fechaHasta, tipoMovimiento, solicitudHoraExtraId, solicitudUsoHorasCompensatoriasId, anulado);
        return Ok(await _bancoHoras.ListMyMovimientosAsync(filter, GetActor(), cancellationToken));
    }

    /// <summary>
    /// Obtiene el saldo de banco de horas de un empleado.
    /// </summary>
    [Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos}")]
    [HttpGet("rrhh/empleado/saldo")]
    public async Task<ActionResult<BancoHorasSaldoDto>> GetSaldoEmpleado(
        [FromQuery] int? empleadoId,
        [FromQuery] string? legajo,
        CancellationToken cancellationToken)
    {
        return Ok(await _bancoHoras.GetSaldoEmpleadoAsync(new BancoHorasEmpleadoSaldoFilter(empleadoId, legajo), GetActor(), cancellationToken));
    }

    /// <summary>
    /// Lista saldos de banco de horas para gestion de RRHH.
    /// </summary>
    [Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos}")]
    [HttpGet("rrhh/saldos")]
    public async Task<ActionResult<IReadOnlyCollection<BancoHorasSaldoDto>>> ListSaldos(
        [FromQuery] int? sectorId,
        [FromQuery] int? empleadoId,
        [FromQuery] string? legajo,
        [FromQuery] EstadoSaldoBancoHoras? estadoSaldo,
        CancellationToken cancellationToken)
    {
        var filter = new BancoHorasSaldoFilter(sectorId, empleadoId, legajo, estadoSaldo);
        return Ok(await _bancoHoras.ListSaldosAsync(filter, GetActor(), cancellationToken));
    }

    /// <summary>
    /// Registra un ajuste positivo en el banco de horas.
    /// </summary>
    [Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos}")]
    [HttpPost("rrhh/ajustes/positivo")]
    public async Task<ActionResult<BancoHorasMovimientoDetailsDto>> RegistrarAjustePositivo(RegistrarAjusteBancoHorasRequest request, CancellationToken cancellationToken)
    {
        var movimiento = await _bancoHoras.RegistrarAjustePositivoAsync(request, GetActor(), cancellationToken);
        return CreatedAtAction(nameof(GetMovimiento), new { id = movimiento.Id }, movimiento);
    }

    /// <summary>
    /// Registra un ajuste negativo en el banco de horas.
    /// </summary>
    [Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos}")]
    [HttpPost("rrhh/ajustes/negativo")]
    public async Task<ActionResult<BancoHorasMovimientoDetailsDto>> RegistrarAjusteNegativo(RegistrarAjusteBancoHorasRequest request, CancellationToken cancellationToken)
    {
        var movimiento = await _bancoHoras.RegistrarAjusteNegativoAsync(request, GetActor(), cancellationToken);
        return CreatedAtAction(nameof(GetMovimiento), new { id = movimiento.Id }, movimiento);
    }

    /// <summary>
    /// Registra el saldo inicial de banco de horas de un empleado.
    /// </summary>
    [Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos}")]
    [HttpPost("rrhh/saldos-iniciales")]
    public async Task<ActionResult<BancoHorasMovimientoDetailsDto>> RegistrarSaldoInicial(RegistrarSaldoInicialBancoHorasRequest request, CancellationToken cancellationToken)
    {
        var movimiento = await _bancoHoras.RegistrarSaldoInicialAsync(request, GetActor(), cancellationToken);
        return CreatedAtAction(nameof(GetMovimiento), new { id = movimiento.Id }, movimiento);
    }

    /// <summary>
    /// Anula un movimiento de banco de horas.
    /// </summary>
    [Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos}")]
    [HttpPost("rrhh/movimientos/{id:int}/anular")]
    public async Task<IActionResult> AnularMovimiento(int id, AnularMovimientoBancoHorasRequest request, CancellationToken cancellationToken)
    {
        await _bancoHoras.AnularMovimientoAsync(id, request, GetActor(), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Obtiene el detalle de un movimiento de banco de horas.
    /// </summary>
    [Authorize(Roles = $"{RoleNames.Administrador},{RoleNames.RecursosHumanos}")]
    [HttpGet("rrhh/movimientos/{id:int}")]
    public async Task<ActionResult<BancoHorasMovimientoDetailsDto>> GetMovimiento(int id, CancellationToken cancellationToken)
    {
        return Ok(await _bancoHoras.GetMovimientoAsync(id, GetActor(), cancellationToken));
    }

    private BancoHorasActor GetActor()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(userId, out var id))
        {
            throw new UnauthorizedAccessException("Usuario autenticado invalido.");
        }

        return new BancoHorasActor(
            id,
            User.IsInRole(RoleNames.Administrador),
            User.IsInRole(RoleNames.Jefe),
            User.IsInRole(RoleNames.RecursosHumanos));
    }
}
