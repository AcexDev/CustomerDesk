namespace CustomerDesk.Api.Contracts.Customers;

public record PatchCustomerDto(string? FullName, string? Email, string? Phone);
