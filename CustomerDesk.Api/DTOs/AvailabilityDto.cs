// DTOs/AvailabilityDto.cs
namespace CustomerDesk.Api.DTOs;

public record AvailabilityDto(
    bool EmailAvailable, 
    bool PhoneAvailable
);