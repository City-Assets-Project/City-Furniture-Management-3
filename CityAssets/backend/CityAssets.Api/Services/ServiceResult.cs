namespace CityAssets.Api.Services;

/// <summary>Why a service refused a request. Each one maps to one HTTP status code.</summary>
public enum ServiceError
{
    Validation, // 400
    NotFound,   // 404
    Conflict,   // 409
}

/// <summary>
/// The result of a service call: either a value, or an error with a clear message.
/// Services return this instead of throwing, and controllers turn it into the HTTP response.
/// </summary>
public class ServiceResult<T>
{
    public T? Value { get; private init; }
    public ServiceError? Error { get; private init; }
    public string? Message { get; private init; }
    public bool IsSuccess => Error is null;

    public static ServiceResult<T> Success(T value) => new() { Value = value };

    public static ServiceResult<T> Fail(ServiceError error, string message) => new() { Error = error, Message = message };
}
