using CustomerDesk.Api.DTOs;

namespace CustomerDesk.Api.Services;

public interface IUserService
{
    Task<UserDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken);

    Task<UserDto?> TryCreateAsync(
        CreateUserDto request,
        CancellationToken cancellationToken);
}