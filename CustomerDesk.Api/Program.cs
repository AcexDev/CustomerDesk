using System.Text.Json.Serialization;
using CustomerDesk.Api.Data;
using CustomerDesk.Api.Endpoints;
using CustomerDesk.Api.Errors;
using CustomerDesk.Api.Services;
using Microsoft.EntityFrameworkCore;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddValidation();
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
    };
});
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddExceptionHandler<AppExceptionHandler>();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
});

builder.Services.AddOpenApi(o =>
{
    o.AddDocumentTransformer<BearerSecurityTransformer>();
    o.AddOperationTransformer<BearerOperationSecurityTransformer>();
});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false;
        o.TokenValidationParameters = new()
        {
            ValidateIssuerSigningKey = true,
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!)),
            ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = "name",
            RoleClaimType = "role"
        };
    });

builder.Services.AddAuthorizationBuilder().AddPolicy("AdminOnly", p =>
    p.RequireAssertion(context => context.User.Claims.Any(claim =>
        (claim.Type == "role" || claim.Type == "roles" || claim.Type == System.Security.Claims.ClaimTypes.Role ||
         claim.Type.EndsWith("/claims/role", StringComparison.OrdinalIgnoreCase)) &&
        string.Equals(claim.Value, "Admin", StringComparison.OrdinalIgnoreCase))));

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();

    foreach (var (name, role) in new[] { ("admin", "Admin"), ("agent", "Agent") })
    {
        if (db.Users.Any(u => u.Username == name)) continue;
        var u = new User { Username = name, Role = role };
        u.PasswordHash = new PasswordHasher<User>().HashPassword(u,
            app.Configuration[$"Seed:{role}Password"] ?? throw new InvalidOperationException($"Seed:{role}Password missing"));
        db.Users.Add(u);
    }
    db.SaveChanges();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "CustomerDesk API v1"));
}

app.UseAuthentication();
app.UseAuthorization();

app.MapAuthEndpoints();
app.MapCustomerEndpoints();

app.Run();
