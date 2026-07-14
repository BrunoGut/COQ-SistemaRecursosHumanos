namespace Application.Auth;

public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
    Task LogoutAsync(CancellationToken cancellationToken);
    Task<AuthenticatedUserDto> GetAuthenticatedUserAsync(int userId, CancellationToken cancellationToken);
    Task ChangeOwnPasswordAsync(int userId, ChangeOwnPasswordRequest request, CancellationToken cancellationToken);
    Task ResetPasswordByAdminAsync(int userId, ResetPasswordRequest request, CancellationToken cancellationToken);
}
