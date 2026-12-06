using CustomerDesk.Api.DTOs;

namespace CustomerDesk.Api.Services;

public interface IAuthService
{
    Task<LoginResponseDto?> LoginAsync(
        LoginDto request,
        CancellationToken cancellationToken);
}