namespace SimpleDMS.Application.Features.Documents.Common;

public sealed record DocumentVersionDto(
    Guid Id,
    Guid DocumentId,
    int VersionNumber,
    string FileName,
    long FileSize,
    DateTimeOffset CreatedAt
);
