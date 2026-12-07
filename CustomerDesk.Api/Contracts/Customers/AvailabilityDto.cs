// DTOs/AvailabilityDto.cs
namespace CustomerDesk.Api.Contracts.Customers;

public record AvailabilityDto(
    bool EmailAvailable, 
    bool PhoneAvailable
);
