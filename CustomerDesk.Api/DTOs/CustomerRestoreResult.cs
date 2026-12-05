namespace CustomerDesk.Api.DTOs;

public enum CustomerRestoreStatus{
    Restored,
    NotFound,
    ContactConflict
};

public sealed record CustomerRestoreResult(
    CustomerRestoreStatus Status,
    CustomerDto? Customer);