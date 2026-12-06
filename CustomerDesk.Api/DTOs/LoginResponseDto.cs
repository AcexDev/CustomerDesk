namespace CustomerDesk.Api.DTOs;

public record LoginResponseDto(string Token, DateTime ExpiresAt);