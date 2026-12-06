namespace CustomerDesk.Api.Contracts.Customers;

public record CustomerDto(
    int Id,
    string FullName,
    string Email,
    string Phone,
    DateTime CreatedAt,
    DateTime? UpdatedAt);
