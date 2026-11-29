// DTOs/CreateUserDto.cs
using System.ComponentModel.DataAnnotations;

namespace CustomerDesk.Api.DTOs;

public record CreateUserDto(
    [Required, StringLength(50, MinimumLength = 3)] string Username,
    [Required, StringLength(100, MinimumLength = 10)] string Password,
    [Required, RegularExpression("^(Admin|Agent)$")] string Role);