using CustomerDesk.Api.Contracts.Users;
using CustomerDesk.Api.Responses;
using CustomerDesk.Api.Services;
using CustomerDesk.Api.Validation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CustomerDesk.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/users")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly IRequestValidator<CreateUserDto> _createUserValidator;

    public UsersController(
        IUserService userService,
        IRequestValidator<CreateUserDto> createUserValidator)
    {
        _userService = userService;
        _createUserValidator = createUserValidator;
    }

    [Authorize(Policy = "AdminOnly")]
    [HttpGet("{id:int}", Name = "GetUser")]
    public async Task<IActionResult> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var user = await _userService.GetByIdAsync(id, cancellationToken);

        if (user is null)
        {
            return NotFound(ApiResponse.Fail("User not found."));
        }

        return Ok(ApiResponse.Ok(user, "User retrieved."));
    }

    [Authorize(Policy = "AdminOnly")]
    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateUserDto request,
        CancellationToken cancellationToken)
    {
        var errors = _createUserValidator.Validate(request);

        if (errors.Count > 0)
        {
            return BadRequest(
                ApiResponse.Fail("Validation failed.", errors.ToArray()));
        }

        var user = await _userService.TryCreateAsync(
            request,
            cancellationToken);

        if (user is null)
        {
            return Conflict(
                ApiResponse.Fail(
                    "That username is already in use.",
                    new ApiError("username", "That username is already in use.")));
        }

        return CreatedAtRoute(
            "GetUser",
            new { id = user.Id },
            ApiResponse.Ok(user, "User created."));
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetCurrentUser(
        CancellationToken cancellationToken
    )
    {
        var subject = User.FindFirst("sub")?.Value;
        if (!int.TryParse(subject, out var userId))
        {
            return Unauthorized(
                ApiResponse.Fail("Invalid Authentication Token.")
            );
        }

         var user = await _userService.GetByIdAsync(
            userId,
            cancellationToken);

        if (user is null)
        {
            return NotFound(
                ApiResponse.Fail("User profile not found."));
        }

        return Ok(ApiResponse.Ok(user, "Profile retrieved."));
    }
}
