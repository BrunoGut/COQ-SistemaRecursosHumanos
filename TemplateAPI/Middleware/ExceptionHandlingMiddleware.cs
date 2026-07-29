using System.Security.Claims;
using Application.Auditoria;
using Application.Common.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TemplateAPI.Security;

namespace TemplateAPI.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, IAuditoriaService auditoria)
    {
        try
        {
            await _next(context);
        }
        catch (Exception exception)
        {
            await TryAuditAuthorizationFailureAsync(context, exception, auditoria);
            await HandleExceptionAsync(context, exception);
        }
    }

    private async Task TryAuditAuthorizationFailureAsync(
        HttpContext context,
        Exception exception,
        IAuditoriaService auditoria)
    {
        if (exception is not (UnauthorizedAccessException or ForbiddenException) ||
            exception.Data.Contains("AuditoriaRegistrada"))
        {
            return;
        }

        try
        {
            var userIdValue = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            var userId = int.TryParse(userIdValue, out var parsedUserId)
                ? parsedUserId
                : (int?)null;
            var entityId = int.TryParse(context.Request.RouteValues["id"]?.ToString(), out var parsedEntityId)
                ? parsedEntityId
                : (int?)null;
            var action = $"Acceso denegado {context.Request.Method} {context.Request.Path}";

            await auditoria.RegistrarAsync(
                new RegistrarAuditoriaRequest(
                    userId,
                    action.Length <= 100 ? action : action[..100],
                    "Endpoint",
                    entityId,
                    null,
                    null,
                    HttpAuditoriaContextAccessor.GetIpv4(context),
                    context.Request.Headers.UserAgent.ToString(),
                    "Denegado",
                    "La accion fue rechazada por falta de permisos."),
                context.RequestAborted);
        }
        catch (Exception auditException)
        {
            _logger.LogError(auditException, "No se pudo registrar la accion rechazada.");
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var problem = exception switch
        {
            ApplicationValidationException => CreateProblem(StatusCodes.Status400BadRequest, "Solicitud inválida", exception.Message),
            BusinessRuleException => CreateProblem(StatusCodes.Status422UnprocessableEntity, "Regla de negocio", exception.Message),
            NotFoundException => CreateProblem(StatusCodes.Status404NotFound, "No encontrado", exception.Message),
            ConflictException => CreateProblem(StatusCodes.Status409Conflict, "Conflicto", exception.Message),
            ForbiddenException => CreateProblem(StatusCodes.Status403Forbidden, "Prohibido", exception.Message),
            UnauthorizedAccessException => CreateProblem(StatusCodes.Status401Unauthorized, "No autorizado", exception.Message),
            DbUpdateConcurrencyException => CreateProblem(StatusCodes.Status409Conflict, "Conflicto de concurrencia", "El registro fue modificado por otro usuario."),
            DbUpdateException => CreateProblem(StatusCodes.Status409Conflict, "Error de persistencia", "No se pudo guardar la información."),
            _ => CreateProblem(StatusCodes.Status500InternalServerError, "Error interno", "Ocurrió un error inesperado.")
        };

        if (problem.Status == StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(exception, "Unhandled exception.");
        }
        else
        {
            _logger.LogWarning(exception, "Handled exception: {Title}", problem.Title);
        }

        context.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsJsonAsync(problem);
    }

    private static ProblemDetails CreateProblem(int status, string title, string detail)
    {
        return new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail
        };
    }
}
