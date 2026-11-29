using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;

namespace CustomerDesk.Api.DTOs;

public record CreateCustomerDto
(
    [Required, StringLength(100)] string FullName,
    [Required, EmailAddress]string Email,
    [Required, Phone] string Phone
);