using MediatR;
using Microsoft.EntityFrameworkCore;
using SimpleDMS.Application.Common.Exceptions;
using SimpleDMS.Application.Common.Interfaces;
using SimpleDMS.Application.Features.Documents.Common;

namespace SimpleDMS.Application.Features.Documents.GetById;

public sealed record GetDocumentByIdQuery(Guid Id) : IRequest<DocumentDto>;

public sealed class GetDocumentByIdQueryHandler(
    IApplicationDbContext dbContext)
    : IRequestHandler<GetDocumentByIdQuery, DocumentDto>
{
    public async Task<DocumentDto> Handle(GetDocumentByIdQuery request, CancellationToken cancellationToken)
    {
        var document = await dbContext.Documents
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException($"Document with id '{request.Id}' was not found.");

        return new DocumentDto(
            document.Id,
            document.Title,
            document.Description,
            document.FileName,
            document.FileSize,
            document.ContentType,
            document.Version,
            document.CreatedBy,
            document.CreatedAt,
            document.UpdatedAt);
    }
}
