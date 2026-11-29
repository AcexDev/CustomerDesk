// DTOs/PatchCustomerDto.cs
using System.ComponentModel.DataAnnotations;

namespace CustomerDesk.Api.DTOs;

public record PatchCustomerDto(
    [StringLength(100), RegularExpression(@"(?s).*\S.*", ErrorMessage = "Full name cannot be empty.")] string? FullName,
    [EmailAddress] string? Email,
    [Phone, RegularExpression(@"(?s).*\S.*", ErrorMessage = "Phone number cannot be empty.")] string? Phone
);