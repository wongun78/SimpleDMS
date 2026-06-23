using MediatR;
using Microsoft.EntityFrameworkCore;
using SimpleDMS.Application.Common.Exceptions;
using SimpleDMS.Application.Common.Interfaces;

namespace SimpleDMS.Application.Features.Documents.Delete;

public sealed record DeleteDocumentCommand(Guid Id) : IRequest;

public sealed class DeleteDocumentCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUser currentUser)
    : IRequestHandler<DeleteDocumentCommand>
{
    public async Task Handle(DeleteDocumentCommand request, CancellationToken cancellationToken)
    {
        var document = await dbContext.Documents
            .FirstOrDefaultAsync(d => d.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException($"Document with id '{request.Id}' was not found.");

        if (document.CreatedBy != currentUser.UserId)
        {
            throw new ForbiddenAccessException("Only the document creator can delete this document.");
        }

        document.IsDeleted = true;
        document.DeletedAt = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
