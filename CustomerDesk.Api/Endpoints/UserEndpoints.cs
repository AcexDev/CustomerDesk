using CustomerDesk.Api.Data;
using CustomerDesk.Api.DTOs;
using CustomerDesk.Api.Models;
using CustomerDesk.Api.Responses;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CustomerDesk.Api.Endpoints;

public static class UserEndpoints
{
    public static void MapUserEndpoints(this WebApplication app)
    {
        app.MapPost("/api/users", async (CreateUserDto request, AppDbContext db) =>
        {
            var username = request.Username.Trim().ToLowerInvariant();

            if (await db.Users.AnyAsync(user => user.Username == username))
                return Results.Json(
                    ApiResponse.Fail(
                        "That username is already in use.",
                        new ApiError("Username", "That username is already in use.")),
                    statusCode: StatusCodes.Status409Conflict);

            var user = new User
            {
                Username = username,
                Role = request.Role
            };

            user.PasswordHash = new PasswordHasher<User>()
                .HashPassword(user, request.Password);

            db.Users.Add(user);
            await db.SaveChangesAsync();

            return Results.Created($"/api/users/{user.Id}", ApiResponse.Ok(new
                {
                    user.Id,
                    user.Username,
                    user.Role
                },
                "User created."));
        })
        .WithTags("Users")
        .AddEndpointFilter<ApiValidationFilter>()
        .RequireAuthorization("AdminOnly");
    }
}
