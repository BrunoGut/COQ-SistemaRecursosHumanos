using System.Security.Claims;
using Domain.Entities;

namespace Application.Common.Contracts;

public interface ITokenService
{
    string CreateToken(Usuario usuario, IReadOnlyCollection<string> roles);
    ClaimsPrincipal? ValidateToken(string token);
}
