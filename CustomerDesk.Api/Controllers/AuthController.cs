using CustomerDesk.Api.Contracts.Auth;
using CustomerDesk.Api.Responses;
using CustomerDesk.Api.Services;
using CustomerDesk.Api.Validation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CustomerDesk.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IRequestValidator<LoginDto> _loginValidator;

    public AuthController(
        IAuthService authService,
        IRequestValidator<LoginDto> loginValidator)
    {
        _authService = authService;
        _loginValidator = loginValidator;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(
        [FromBody] LoginDto request,
        CancellationToken cancellationToken)
    {
        var errors = _loginValidator.Validate(request);

        if (errors.Count > 0)
        {
            return BadRequest(
                ApiResponse.Fail("Validation failed.", errors.ToArray()));
        }

        var login = await _authService.LoginAsync(
            request,
            cancellationToken);

        if (login is null)
        {
            return Unauthorized(
                ApiResponse.Fail("Invalid username or password."));
        }

        return Ok(ApiResponse.Ok(login, "Login successful."));
    }
}
