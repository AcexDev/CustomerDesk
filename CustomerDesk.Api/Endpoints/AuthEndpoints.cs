using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using CustomerDesk.Api.Data;
using CustomerDesk.Api.DTOs;
using CustomerDesk.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace CustomerDesk.Api.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    {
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
                return Results.Unauthorized();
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

            return Results.Ok(new { token = tokenText, expiresAt });
        })
        .AllowAnonymous();
    }
}
