using CustomerDesk.Api.Data;
using CustomerDesk.Api.Contracts.Users;
using Microsoft.AspNetCore.Identity;
using CustomerDesk.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CustomerDesk.Api.Services;

public class UserService : IUserService
{
    private readonly AppDbContext _db;
    private readonly ILogger<UserService> _logger;
    private readonly PasswordHasher<User> _passwordHasher = new();
    public UserService(
        AppDbContext db,
        ILogger<UserService> logger
    )
    {
        _db = db;
        _logger = logger;
    }

    public async Task<UserDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken)
    {
        return await _db.Users
                        .AsNoTracking()
                        .Where(user => user.Id == id)
                        .Select(user => new UserDto(user.Id, user.Username, user.Role))
                        .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<UserDto?> TryCreateAsync(
        CreateUserDto request,
        CancellationToken cancellationToken
    )
    {
        var username = request.Username.Trim().ToLowerInvariant();
        var usernameAlreadyUsed = await _db.Users.AnyAsync(
            user => user.Username == username,
            cancellationToken
        );

        if (usernameAlreadyUsed)
        {
            _logger.LogWarning(
                "User account creation rejected because the username already exists.");

            return null;
        }
        var user = new User{
            Username = username,
            Role = request.Role
        };

        user.PasswordHash = _passwordHasher.HashPassword(
            user,
            request.Password
        );
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        _logger.LogInformation(
            "User account {UserId} created with role {Role}.",
            user.Id,
            user.Role);

        return new UserDto(user.Id, user.Username, user.Role);
    }
}
