using MediatR;
using SimpleDMS.Application.Common.Interfaces;
using SimpleDMS.Application.Features.Documents.Common;
using SimpleDMS.Domain.Entities;

namespace SimpleDMS.Application.Features.Documents.Upload;

public sealed record UploadDocumentCommand(
    string Title,
    string? Description,
    string FileName,
    long FileSize,
    string ContentType,
    Stream FileStream) : IRequest<DocumentDto>;

public sealed class UploadDocumentCommandHandler(
    IApplicationDbContext dbContext,
    IFileStorageService fileStorageService,
    ICurrentUser currentUser)
    : IRequestHandler<UploadDocumentCommand, DocumentDto>
{
    public async Task<DocumentDto> Handle(UploadDocumentCommand request, CancellationToken cancellationToken)
    {
        var filePath = await fileStorageService.SaveFileAsync(
            request.FileStream, request.FileName, cancellationToken);

        var document = new Document
        {
            Title = request.Title.Trim(),
            Description = request.Description?.Trim(),
            FileName = request.FileName,
            FileSize = request.FileSize,
            ContentType = request.ContentType,
            FilePath = filePath,
            Version = 1,
            CreatedBy = currentUser.UserId
        };

        dbContext.Documents.Add(document);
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
