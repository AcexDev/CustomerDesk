// DTOs/LoginDto.cs
using System.ComponentModel.DataAnnotations;

namespace CustomerDesk.Api.DTOs;

public record LoginDto(
    [Required] string Username, 
    [Required] string Password
);