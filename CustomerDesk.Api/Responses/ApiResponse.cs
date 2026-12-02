namespace CustomerDesk.Api.Responses;

public sealed record ApiResponse(
    bool Success,
    string Message,
    object? Data,
    IReadOnlyList<ApiError> Errors,
    object? Meta)
{
    public static ApiResponse Ok(object? data, string message, object? meta = null) =>
        new(true, message, data, [], meta);

    public static ApiResponse Fail(string message, params ApiError[] errors) =>
        new(false, message, null, errors, null);

    public static async Task WriteFailureAsync(
        HttpContext context,
        string message,
        int statusCode,
        params ApiError[] errors)
    {
        context.Response.StatusCode = statusCode;
        await context.Response.WriteAsJsonAsync(
            Fail(message, errors),
            context.RequestAborted);
    }
}

public sealed record ApiError(string? Field, string Message);
