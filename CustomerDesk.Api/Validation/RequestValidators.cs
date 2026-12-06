using System.Net.Mail;
using CustomerDesk.Api.Contracts.Auth;
using CustomerDesk.Api.Contracts.Customers;
using CustomerDesk.Api.Contracts.Users;
using CustomerDesk.Api.Responses;

namespace CustomerDesk.Api.Validation;

public sealed class CreateUserValidator : IRequestValidator<CreateUserDto>
{
    public IReadOnlyList<ApiError> Validate(CreateUserDto request)
    {
        var errors = new List<ApiError>();

        if (string.IsNullOrWhiteSpace(request.Username) ||
            request.Username.Trim().Length is < 3 or > 50)
            errors.Add(new("username", "Username must contain between 3 and 50 characters."));

        if (string.IsNullOrWhiteSpace(request.Password) ||
            request.Password.Length is < 10 or > 100)
            errors.Add(new("password", "Password must contain between 10 and 100 characters."));

        if (request.Role is not ("Admin" or "Agent"))
            errors.Add(new("role", "Role must be either Admin or Agent."));

        return errors;
    }
}

public sealed class LoginValidator : IRequestValidator<LoginDto>
{
    public IReadOnlyList<ApiError> Validate(LoginDto request)
    {
        var errors = new List<ApiError>();

        if (string.IsNullOrWhiteSpace(request.Username))
            errors.Add(new("username", "Username is required."));

        if (string.IsNullOrWhiteSpace(request.Password))
            errors.Add(new("password", "Password is required."));

        return errors;
    }
}

public sealed class CreateCustomerValidator : IRequestValidator<CreateCustomerDto>
{
    public IReadOnlyList<ApiError> Validate(CreateCustomerDto request) =>
        CustomerRequestRules.Validate(request.FullName, request.Email, request.Phone);
}

public sealed class UpdateCustomerValidator : IRequestValidator<UpdateCustomerDto>
{
    public IReadOnlyList<ApiError> Validate(UpdateCustomerDto request) =>
        CustomerRequestRules.Validate(request.FullName, request.Email, request.Phone);
}

public sealed class PatchCustomerValidator : IRequestValidator<PatchCustomerDto>
{
    public IReadOnlyList<ApiError> Validate(PatchCustomerDto request)
    {
        var errors = new List<ApiError>();

        if (request.FullName is null && request.Email is null && request.Phone is null)
            errors.Add(new(null, "Provide at least one customer field to update."));

        if (request.FullName is not null &&
            (string.IsNullOrWhiteSpace(request.FullName) || request.FullName.Trim().Length > 100))
            errors.Add(new("fullName", "Full name is required and must not exceed 100 characters."));

        if (request.Email is not null && !CustomerRequestRules.IsValidEmail(request.Email))
            errors.Add(new("email", "Provide a valid email address."));

        if (request.Phone is not null && !CustomerRequestRules.IsValidPhone(request.Phone))
            errors.Add(new("phone", "Provide a valid phone number containing 7 to 15 digits."));

        return errors;
    }
}

static class CustomerRequestRules
{
    public static IReadOnlyList<ApiError> Validate(string fullName, string email, string phone)
    {
        var errors = new List<ApiError>();

        if (string.IsNullOrWhiteSpace(fullName) || fullName.Trim().Length > 100)
            errors.Add(new("fullName", "Full name is required and must not exceed 100 characters."));

        if (!IsValidEmail(email))
            errors.Add(new("email", "Provide a valid email address."));

        if (!IsValidPhone(phone))
            errors.Add(new("phone", "Provide a valid phone number containing 7 to 15 digits."));

        return errors;
    }

    public static bool IsValidEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return false;

        var value = email.Trim();
        return MailAddress.TryCreate(value, out var address) &&
            string.Equals(address.Address, value, StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsValidPhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
            return false;

        var digitCount = 0;
        foreach (var character in phone)
        {
            if (char.IsDigit(character))
                digitCount++;
            else if (character is not ('+' or '-' or '(' or ')' or '.' or ' '))
                return false;
        }

        return digitCount is >= 7 and <= 15;
    }
}
