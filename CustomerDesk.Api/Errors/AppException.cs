// Errors/AppException.cs
namespace CustomerDesk.Api.Errors;

public abstract class AppException(int status, string title, string detail) : Exception(detail)
{
    public int Status { get; } = status;
    public string Title { get; } = title;
}

public class NotFoundException(string detail) : AppException(404, "Not found", detail);

public class ConflictException(string detail) : AppException(409, "Conflict", detail);