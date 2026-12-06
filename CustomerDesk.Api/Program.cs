using CustomerDesk.Api.Data;
using CustomerDesk.Api.Responses;
using CustomerDesk.Api.Contracts.Auth;
using CustomerDesk.Api.Contracts.Customers;
using CustomerDesk.Api.Contracts.Users;
using CustomerDesk.Api.Validation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.IdentityModel.Tokens;
using CustomerDesk.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using Serilog;
using Serilog.Events;
using CustomerDesk.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((_, loggerConfiguration) => loggerConfiguration
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File(
        path: Path.Combine(builder.Environment.ContentRootPath, "logs", "customerdesk-.log"),
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 14));

var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("JWT signing key is missing.");

var signingKey = Convert.FromBase64String(jwtKey);

var issuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException("JWT issuer is missing.");

var audience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException("JWT audience is missing.");

builder.AddCustomerDeskDb();
builder.Services.AddSingleton<IRequestValidator<CreateUserDto>, CreateUserValidator>();
builder.Services.AddSingleton<IRequestValidator<LoginDto>, LoginValidator>();
builder.Services.AddSingleton<IRequestValidator<CreateCustomerDto>, CreateCustomerValidator>();
builder.Services.AddSingleton<IRequestValidator<UpdateCustomerDto>, UpdateCustomerValidator>();
builder.Services.AddSingleton<IRequestValidator<PatchCustomerDto>, PatchCustomerValidator>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT"
        };

        return Task.CompletedTask;
    });

    options.AddOperationTransformer((operation, context, _) =>
    {
        var metadata = context.Description.ActionDescriptor.EndpointMetadata;

        if (metadata.OfType<IAllowAnonymous>().Any() || !metadata.OfType<IAuthorizeData>().Any())
            return Task.CompletedTask;

        operation.Security ??= [];
        operation.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = []
        });

        return Task.CompletedTask;
    });
});

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(signingKey),

            ValidateIssuer = true,
            ValidIssuer = issuer,

            ValidateAudience = true,
            ValidAudience = audience,

            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            RoleClaimType = "role"
        };
        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                await ApiResponse.WriteFailureAsync(
                    context.HttpContext,
                    "Authentication is required.",
                    StatusCodes.Status401Unauthorized);
            },
            OnForbidden = async context =>
            {
                await ApiResponse.WriteFailureAsync(
                    context.HttpContext,
                    "You are not authorized to perform this action.",
                    StatusCodes.Status403Forbidden);
            }
        };
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));

builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddControllers();

var app = builder.Build();

app.Use(async (context, next) =>
{
    var stopwatch = System.Diagnostics.Stopwatch.StartNew();

    try
    {
        await next(context);
    }
    finally
    {
        stopwatch.Stop();
        app.Logger.LogInformation(
            "HTTP {Method} {Path} returned {StatusCode} in {ElapsedMilliseconds} ms. TraceId: {TraceId}",
            context.Request.Method,
            context.Request.Path,
            context.Response.StatusCode,
            stopwatch.ElapsedMilliseconds,
            context.TraceIdentifier);
    }
});

app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
{
    var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
    app.Logger.LogError(exception, "Unhandled request exception.");

    if (context.Response.HasStarted)
        return;

    context.Response.Clear();
    await ApiResponse.WriteFailureAsync(
        context,
        "An unexpected error occurred.",
        StatusCodes.Status500InternalServerError);
}));

app.UseStatusCodePages(async statusContext =>
{
    var statusCode = statusContext.HttpContext.Response.StatusCode;
    var message = statusCode switch
    {
        StatusCodes.Status404NotFound => "Resource not found.",
        StatusCodes.Status405MethodNotAllowed => "HTTP method is not allowed for this resource.",
        _ => "The request could not be completed."
    };

    await ApiResponse.WriteFailureAsync(
        statusContext.HttpContext,
        message,
        statusCode);
});

app.MigrateDb();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    if (!db.Users.Any(user => user.Role == "Admin"))
    {
        var username = app.Configuration["BootstrapAdmin:Username"]?.Trim().ToLowerInvariant();
        var password = app.Configuration["BootstrapAdmin:Password"];

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException("Bootstrap admin credentials are missing.");

        var admin = new User
        {
            Username = username,
            Role = "Admin"
        };

        admin.PasswordHash = new PasswordHasher<User>()
            .HashPassword(admin, password);

        db.Users.Add(admin);
        db.SaveChanges();
    }
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "CustomerDesk API v1"));
}
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
