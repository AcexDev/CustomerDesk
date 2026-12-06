using CustomerDesk.Api.Contracts.Auth;

namespace CustomerDesk.Api.Services;

public interface IAuthService
{
    Task<LoginResponseDto?> LoginAsync(
        LoginDto request,
        CancellationToken cancellationToken);
}
