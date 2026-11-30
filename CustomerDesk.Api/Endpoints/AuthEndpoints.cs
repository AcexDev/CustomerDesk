// Endpoints/AuthEndpoints.cs
using System.Security.Claims;
using System.Text;
using CustomerDesk.Api.Data;
using CustomerDesk.Api.DTOs;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using CustomerDesk.Api.Errors;

namespace CustomerDesk.Api.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    {
        app.MapPost("/api/auth/login", async (LoginDto dto, AppDbContext db, IConfiguration cfg) =>
        {
            var username = dto.Username.Trim().ToLowerInvariant();
            var user = await db.Users.FirstOrDefaultAsync(u => u.Username == username);
            if (user is null ||
                new PasswordHasher<User>().VerifyHashedPassword(user, user.PasswordHash, dto.Password) == PasswordVerificationResult.Failed)
                return Results.Problem(statusCode: 401, title: "Unauthorized", detail: "Invalid username or password.");

            var expires = DateTime.UtcNow.AddMinutes(30);
            var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity([
                    new Claim("sub", user.Id.ToString()),
                    new Claim("name", user.Username),
                    new Claim("role", user.Role)]),
                Issuer = cfg["Jwt:Issuer"],
                Audience = cfg["Jwt:Audience"],
                Expires = expires,
                SigningCredentials = new(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(cfg["Jwt:Key"]!)),
                    SecurityAlgorithms.HmacSha256)
            });
            return Results.Ok(new { token, expiresAt = expires });
        }).WithTags("Auth").AllowAnonymous();

        app.MapPost("/api/users", async (CreateUserDto dto, AppDbContext db) =>
        {
            var name = dto.Username.Trim().ToLowerInvariant();
            if (await db.Users.AnyAsync(u => u.Username == name))
                throw new ConflictException("Username is already taken.");

            var u = new User { Username = name, Role = dto.Role };
            u.PasswordHash = new PasswordHasher<User>().HashPassword(u, dto.Password);
            db.Users.Add(u);
            await db.SaveChangesAsync();
            return Results.Created($"/api/users/{u.Id}", new { u.Id, u.Username, u.Role });
        }).WithTags("Users").RequireAuthorization("AdminOnly");

        app.MapGet("/api/auth/me", async (ClaimsPrincipal principal, AppDbContext db) =>
        {
            if (!int.TryParse(principal.FindFirst("sub")?.Value, out var id))
                return Results.Unauthorized();

            var user = await db.Users.FindAsync(id);
            return user is null
                ? Results.Unauthorized()
                : Results.Ok(new { user.Id, user.Username, user.Role });
        }).WithTags("Auth").RequireAuthorization();
    }
}
