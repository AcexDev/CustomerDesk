using CustomerDesk.Api.DTOs;

namespace CustomerDesk.Api.Services;

public interface ICustomerService
{
    Task<List<CustomerDto>> SearchAsync(string? name, string? email);
    Task<CustomerDto> GetAsync(int id);
    Task<CustomerDto> CreateAsync(CreateCustomerDto dto);
    Task<CustomerDto> UpdateAsync(int id, UpdateCustomerDto dto);
    Task<CustomerDto> PatchAsync(int id, PatchCustomerDto dto);
    Task DeleteAsync(int id);
    Task<AvailabilityDto> CheckAvailabilityAsync(string? email, string? phone);
    Task<List<CustomerDto>> ListDeletedAsync();
    Task<CustomerDto> RestoreAsync(int id);
}