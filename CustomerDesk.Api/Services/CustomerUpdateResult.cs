using CustomerDesk.Api.Contracts.Customers;

namespace CustomerDesk.Api.Services;

public enum CustomerUpdateStatus
{
    Updated,
    NotFound,
    ContactConflict
}

public sealed record CustomerUpdateResult(
    CustomerUpdateStatus Status,
    CustomerDto? Customer);
