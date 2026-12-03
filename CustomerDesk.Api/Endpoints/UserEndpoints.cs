using CustomerDesk.Api.Data;
using CustomerDesk.Api.DTOs;
using CustomerDesk.Api.Models;
using CustomerDesk.Api.Responses;
using CustomerDesk.Api.Validation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CustomerDesk.Api.Endpoints;

public static class UserEndpoints
{
    public static void MapUserEndpoints(this WebApplication app)
    {
        var logger = app.Services.GetRequiredService<ILoggerFactory>()
            .CreateLogger(typeof(UserEndpoints));

        app.MapGet("/api/users/{id:int}", async (int id, AppDbContext db) =>
        {
            var user = await db.Users
                .Where(user => user.Id == id)
                .Select(user => new { user.Id, user.Username, user.Role })
                .FirstOrDefaultAsync();

            return user is null
                ? Results.NotFound(ApiResponse.Fail("User not found."))
                : Results.Ok(ApiResponse.Ok(user, "User retrieved."));
        })
        .WithTags("Users")
        .RequireAuthorization("AdminOnly");

        app.MapPost("/api/users", async (
            CreateUserDto request,
            AppDbContext db) =>
        {
            var username = request.Username.Trim().ToLowerInvariant();

            if (await db.Users.AnyAsync(user => user.Username == username))
            {
                logger.LogWarning("User account creation rejected because the username already exists.");
                return Results.Json(
                    ApiResponse.Fail(
                        "That username is already in use.",
                        new ApiError("Username", "That username is already in use.")),
                    statusCode: StatusCodes.Status409Conflict);
            }

            var user = new User
            {
                Username = username,
                Role = request.Role
            };

            user.PasswordHash = new PasswordHasher<User>()
                .HashPassword(user, request.Password);

            db.Users.Add(user);
            await db.SaveChangesAsync();
            logger.LogInformation(
                "User account {UserId} created with role {Role}.",
                user.Id,
                user.Role);

            return Results.Created($"/api/users/{user.Id}", ApiResponse.Ok(new
                {
                    user.Id,
                    user.Username,
                    user.Role
                },
                "User created."));
        })
        .WithTags("Users")
        .AddEndpointFilter<RequestValidationFilter<CreateUserDto>>()
        .RequireAuthorization("AdminOnly");
    }
}
