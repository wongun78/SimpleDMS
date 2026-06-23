using MediatR;
using Microsoft.EntityFrameworkCore;
using SimpleDMS.Application.Common.Exceptions;
using SimpleDMS.Application.Common.Interfaces;
using SimpleDMS.Application.Features.Documents.Common;

namespace SimpleDMS.Application.Features.Documents.GetVersions;

public sealed record GetDocumentVersionsQuery(Guid DocumentId) : IRequest<IReadOnlyCollection<DocumentVersionDto>>;

public sealed class GetDocumentVersionsQueryHandler(
    IApplicationDbContext dbContext)
    : IRequestHandler<GetDocumentVersionsQuery, IReadOnlyCollection<DocumentVersionDto>>
{
    public async Task<IReadOnlyCollection<DocumentVersionDto>> Handle(
        GetDocumentVersionsQuery request, CancellationToken cancellationToken)
    {
        var documentExists = await dbContext.Documents
            .AnyAsync(d => d.Id == request.DocumentId, cancellationToken);

        if (!documentExists)
        {
            throw new NotFoundException($"Document with id '{request.DocumentId}' was not found.");
        }

        var versions = await dbContext.DocumentVersions
            .AsNoTracking()
            .Where(v => v.DocumentId == request.DocumentId)
            .OrderByDescending(v => v.VersionNumber)
            .Select(v => new DocumentVersionDto(
                v.Id,
                v.DocumentId,
                v.VersionNumber,
                v.FileName,
                v.FileSize,
                v.CreatedAt))
            .ToListAsync(cancellationToken);

        return versions;
    }
}
