namespace SimpleDMS.Application.Features.Auth.Common;

public sealed record AuthResultDto(
    Guid UserId,
    string Email,
    string FullName,
    string Role,
    string AccessToken,
    DateTimeOffset ExpiresAt
);
