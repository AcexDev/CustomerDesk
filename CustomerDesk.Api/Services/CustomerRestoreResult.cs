using CustomerDesk.Api.Contracts.Customers;

namespace CustomerDesk.Api.Services;

public enum CustomerRestoreStatus{
    Restored,
    NotFound,
    ContactConflict
};

public sealed record CustomerRestoreResult(
    CustomerRestoreStatus Status,
    CustomerDto? Customer);
