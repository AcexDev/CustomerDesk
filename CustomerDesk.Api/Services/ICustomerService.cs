using CustomerDesk.Api.Contracts.Customers;
namespace CustomerDesk.Api.Services;

public interface ICustomerService
{
    Task<PagedResult<CustomerDto>> GetAllAsync(
        string? name,
        string? email,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<CustomerDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken);

    Task<AvailabilityDto> CheckAvailabilityAsync(
        string? email,
        string? phone,
        CancellationToken cancellationToken
    );

    Task<CustomerDto?> TryCreateAsync(
        CreateCustomerDto request,
        CancellationToken cancellationToken
    );

    Task<CustomerUpdateResult> UpdateAsync(
        int id,
        UpdateCustomerDto request,
        CancellationToken cancellationToken);

    Task<CustomerUpdateResult> PatchAsync(
        int id,
        PatchCustomerDto request,
        CancellationToken cancellationToken);
    
    Task<bool> DeleteAsync(
    int id,
    CancellationToken cancellationToken);

    Task<IReadOnlyList<CustomerDto>> GetDeletedAsync(
        CancellationToken cancellationToken
    );

    Task<CustomerRestoreResult> RestoreAsync(
        int id,
        CancellationToken cancellationToken);
}
