namespace SimpleDMS.Application.Features.Documents.Common;

public sealed record DocumentDto(
    Guid Id,
    string Title,
    string? Description,
    string FileName,
    long FileSize,
    string ContentType,
    int Version,
    Guid? CreatedBy,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);
