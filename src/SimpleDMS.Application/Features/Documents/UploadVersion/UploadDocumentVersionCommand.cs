using MediatR;
using Microsoft.EntityFrameworkCore;
using SimpleDMS.Application.Common.Exceptions;
using SimpleDMS.Application.Common.Interfaces;
using SimpleDMS.Application.Features.Documents.Common;
using SimpleDMS.Domain.Entities;

namespace SimpleDMS.Application.Features.Documents.UploadVersion;

public sealed record UploadDocumentVersionCommand(
    Guid DocumentId,
    string FileName,
    long FileSize,
    string ContentType,
    Stream FileStream) : IRequest<DocumentDto>;

public sealed class UploadDocumentVersionCommandHandler(
    IApplicationDbContext dbContext,
    IFileStorageService fileStorageService,
    ICurrentUser currentUser)
    : IRequestHandler<UploadDocumentVersionCommand, DocumentDto>
{
    public async Task<DocumentDto> Handle(UploadDocumentVersionCommand request, CancellationToken cancellationToken)
    {
        var document = await dbContext.Documents
            .FirstOrDefaultAsync(d => d.Id == request.DocumentId, cancellationToken)
            ?? throw new NotFoundException($"Document with id '{request.DocumentId}' was not found.");

        if (document.CreatedBy != currentUser.UserId)
        {
            throw new ForbiddenAccessException("Only the document creator can upload a new version.");
        }

        // Save current version to history
        var versionRecord = new DocumentVersion
        {
            DocumentId = document.Id,
            VersionNumber = document.Version,
            FileName = document.FileName,
            FileSize = document.FileSize,
            FilePath = document.FilePath
        };

        dbContext.DocumentVersions.Add(versionRecord);

        // Upload new file
        var newFilePath = await fileStorageService.SaveFileAsync(
            request.FileStream, request.FileName, cancellationToken);

        // Update document with new version
        document.Version++;
        document.FileName = request.FileName;
        document.FileSize = request.FileSize;
        document.ContentType = request.ContentType;
        document.FilePath = newFilePath;

        await dbContext.SaveChangesAsync(cancellationToken);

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
