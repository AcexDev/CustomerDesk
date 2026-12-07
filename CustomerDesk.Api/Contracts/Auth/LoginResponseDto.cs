namespace CustomerDesk.Api.Contracts.Auth;

public record LoginResponseDto(string Token, DateTime ExpiresAt);
