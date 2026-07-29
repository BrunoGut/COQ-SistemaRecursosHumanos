using System.Net;
using System.Net.Sockets;
using System.Security.Claims;
using Application.Common.Contracts;

namespace TemplateAPI.Security;

public sealed class HttpAuditoriaContextAccessor : IAuditoriaContextAccessor
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpAuditoriaContextAccessor(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public int? UsuarioId
    {
        get
        {
            var userId = _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(userId, out var id) ? id : null;
        }
    }

    public string? DireccionIp => GetIpv4(_httpContextAccessor.HttpContext);

    public string? UserAgent
    {
        get
        {
            var context = _httpContextAccessor.HttpContext;
            return context is not null &&
                   context.Request.Headers.TryGetValue("User-Agent", out var userAgent)
                ? userAgent.ToString()
                : null;
        }
    }

    public static string? GetIpv4(HttpContext? context)
    {
        var address = context?.Connection.RemoteIpAddress;
        if (address is null)
        {
            return null;
        }

        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            return address.ToString();
        }

        if (address.IsIPv4MappedToIPv6)
        {
            return address.MapToIPv4().ToString();
        }

        return address.Equals(IPAddress.IPv6Loopback)
            ? IPAddress.Loopback.ToString()
            : null;
    }
}
