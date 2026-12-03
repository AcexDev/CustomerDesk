using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using CustomerDesk.Api.Data;
using CustomerDesk.Api.DTOs;
using CustomerDesk.Api.Models;
using CustomerDesk.Api.Responses;
using CustomerDesk.Api.Validation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace CustomerDesk.Api.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    {
        var logger = app.Services.GetRequiredService<ILoggerFactory>()
            .CreateLogger(typeof(AuthEndpoints));

        app.MapPost("/api/auth/login", async (
            LoginDto request,
            AppDbContext db,
            IConfiguration configuration) =>
        {
            var username = request.Username.Trim().ToLowerInvariant();

            var user = await db.Users
                .FirstOrDefaultAsync(user => user.Username == username);

            if (user is null ||
                new PasswordHasher<User>().VerifyHashedPassword(
                    user,
                    user.PasswordHash,
                    request.Password) == PasswordVerificationResult.Failed)
            {
                logger.LogWarning("Login attempt rejected.");
                return Results.Json(
                    ApiResponse.Fail("Invalid username or password."),
                    statusCode: StatusCodes.Status401Unauthorized);
            }

            var key = new SymmetricSecurityKey(
                Convert.FromBase64String(configuration["Jwt:Key"]!));

            var credentials = new SigningCredentials(
                key,
                SecurityAlgorithms.HmacSha256);

            var expiresAt = DateTime.UtcNow.AddMinutes(30);

            var token = new JwtSecurityToken(
                issuer: configuration["Jwt:Issuer"],
                audience: configuration["Jwt:Audience"],
                claims:
                [
                    new Claim("sub", user.Id.ToString()),
                    new Claim("name", user.Username),
                    new Claim("role", user.Role)
                ],
                expires: expiresAt,
                signingCredentials: credentials);

            var tokenText = new JwtSecurityTokenHandler().WriteToken(token);
            logger.LogInformation("User {UserId} logged in.", user.Id);

            return Results.Ok(ApiResponse.Ok(
                new { token = tokenText, expiresAt },
                "Login successful."));
        })
        .AllowAnonymous()
        .AddEndpointFilter<RequestValidationFilter<LoginDto>>();
    }
}
