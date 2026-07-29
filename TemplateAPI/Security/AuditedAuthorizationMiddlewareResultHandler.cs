using Application.Auditoria;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;

namespace TemplateAPI.Security;

public sealed class AuditedAuthorizationMiddlewareResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _defaultHandler = new();
    private readonly ILogger<AuditedAuthorizationMiddlewareResultHandler> _logger;

    public AuditedAuthorizationMiddlewareResultHandler(
        ILogger<AuditedAuthorizationMiddlewareResultHandler> logger)
    {
        _logger = logger;
    }

    public async Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        if (authorizeResult.Challenged || authorizeResult.Forbidden)
        {
            await TryAuditDeniedRequestAsync(context, authorizeResult);
        }

        await _defaultHandler.HandleAsync(next, context, policy, authorizeResult);
    }

    private async Task TryAuditDeniedRequestAsync(
        HttpContext context,
        PolicyAuthorizationResult authorizeResult)
    {
        try
        {
            var auditoria = context.RequestServices.GetRequiredService<IAuditoriaService>();
            var action = CreateDeniedAction(context.Request);
            var entityId = int.TryParse(context.Request.RouteValues["id"]?.ToString(), out var parsedEntityId)
                ? parsedEntityId
                : (int?)null;

            await auditoria.RegistrarAsync(
                new RegistrarAuditoriaRequest(
                    GetUserId(context),
                    action,
                    "Endpoint",
                    entityId,
                    null,
                    null,
                    HttpAuditoriaContextAccessor.GetIpv4(context),
                    context.Request.Headers.UserAgent.ToString(),
                    authorizeResult.Forbidden ? "Denegado" : "No autenticado",
                    "La politica de autorizacion rechazo la solicitud."),
                context.RequestAborted);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "No se pudo registrar el intento de acceso denegado.");
        }
    }

    private static int? GetUserId(HttpContext context)
    {
        var userId = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(userId, out var id) ? id : null;
    }

    private static string CreateDeniedAction(HttpRequest request)
    {
        var action = $"Acceso denegado {request.Method} {request.Path}";
        return action.Length <= 100 ? action : action[..100];
    }
}
