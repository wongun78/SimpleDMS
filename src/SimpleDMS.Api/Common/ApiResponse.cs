using System.Text.Json.Serialization;

namespace SimpleDMS.Api.Common;

public sealed class ApiResponse<T>
{
    [JsonPropertyName("success")]
    public bool Success { get; init; }

    [JsonPropertyName("data")]
    public T? Data { get; init; }

    [JsonPropertyName("message")]
    public string Message { get; init; } = string.Empty;

    [JsonPropertyName("errors")]
    public IReadOnlyCollection<string>? Errors { get; init; }

    public static ApiResponse<T> Ok(T? data, string message)
        => new()
        {
            Success = true,
            Data = data,
            Message = message
        };

    public static ApiResponse<T> Fail(string message, IReadOnlyCollection<string>? errors = null)
        => new()
        {
            Success = false,
            Message = message,
            Errors = errors
        };
}
