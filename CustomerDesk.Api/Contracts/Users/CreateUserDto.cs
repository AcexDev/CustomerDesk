namespace CustomerDesk.Api.Contracts.Users;

public record CreateUserDto(string Username, string Password, string Role);
