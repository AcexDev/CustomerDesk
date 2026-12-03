using CustomerDesk.Api.Responses;

namespace CustomerDesk.Api.Validation;

public sealed class RequestValidationFilter<TRequest>(
    IRequestValidator<TRequest> validator) : IEndpointFilter
    where TRequest : class
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var request = context.Arguments.OfType<TRequest>().FirstOrDefault();

        if (request is null)
            return Results.BadRequest(ApiResponse.Fail("A request body is required."));

        var errors = validator.Validate(request);
        if (errors.Count > 0)
            return Results.BadRequest(ApiResponse.Fail("Validation failed.", errors.ToArray()));

        return await next(context);
    }
}
