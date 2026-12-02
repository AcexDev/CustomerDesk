using System.ComponentModel.DataAnnotations;
using CustomerDesk.Api.Responses;

namespace CustomerDesk.Api.Endpoints;

public sealed class ApiValidationFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var errors = new List<ApiError>();

        foreach (var argument in context.Arguments)
        {
            if (argument is null ||
                argument.GetType().Namespace != "CustomerDesk.Api.DTOs")
                continue;

            var validationResults = new List<ValidationResult>();
            Validator.TryValidateObject(
                argument,
                new ValidationContext(argument),
                validationResults,
                validateAllProperties: true);

            foreach (var validationResult in validationResults)
            {
                var message = validationResult.ErrorMessage ?? "The value is invalid.";
                var fields = validationResult.MemberNames.DefaultIfEmpty(string.Empty);
                errors.AddRange(fields.Select(field => new ApiError(
                    string.IsNullOrWhiteSpace(field) ? null : field,
                    message)));
            }
        }

        if (errors.Count > 0)
            return Results.BadRequest(
                ApiResponse.Fail("Validation failed.", errors.ToArray()));

        return await next(context);
    }
}
