namespace CustomerDesk.Api.DTOs;

public record CustomerDto
(
    int Id,
    string FullName,
    string Email,
    string Phone,
    DateTime CreatedAt
,
    DateTime? updatedAt);