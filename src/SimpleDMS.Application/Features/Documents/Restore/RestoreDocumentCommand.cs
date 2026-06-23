using MediatR;
using Microsoft.EntityFrameworkCore;
using SimpleDMS.Application.Common.Exceptions;
using SimpleDMS.Application.Common.Interfaces;

namespace SimpleDMS.Application.Features.Documents.Restore;

public sealed record RestoreDocumentCommand(Guid Id) : IRequest;

public sealed class RestoreDocumentCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUser currentUser)
    : IRequestHandler<RestoreDocumentCommand>
{
    public async Task Handle(RestoreDocumentCommand request, CancellationToken cancellationToken)
    {
        var document = await dbContext.Documents
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(d => d.Id == request.Id && d.IsDeleted, cancellationToken)
            ?? throw new NotFoundException($"Deleted document with id '{request.Id}' was not found.");

        if (document.CreatedBy != currentUser.UserId)
        {
            throw new ForbiddenAccessException("Only the document creator can restore this document.");
        }

        document.IsDeleted = false;
        document.DeletedAt = null;

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
