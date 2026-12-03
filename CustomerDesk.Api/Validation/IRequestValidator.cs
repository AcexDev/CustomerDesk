using CustomerDesk.Api.Responses;

namespace CustomerDesk.Api.Validation;

public interface IRequestValidator<in TRequest>
{
    IReadOnlyList<ApiError> Validate(TRequest request);
}
