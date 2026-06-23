using MediatR;
using Microsoft.EntityFrameworkCore;
using SimpleDMS.Application.Common.Exceptions;
using SimpleDMS.Application.Common.Interfaces;

namespace SimpleDMS.Application.Features.Documents.Download;

public sealed record DownloadDocumentQuery(Guid Id) : IRequest<DownloadDocumentResult>;

public sealed record DownloadDocumentResult(
    Stream FileStream,
    string FileName,
    string ContentType);

public sealed class DownloadDocumentQueryHandler(
    IApplicationDbContext dbContext,
    IFileStorageService fileStorageService)
    : IRequestHandler<DownloadDocumentQuery, DownloadDocumentResult>
{
    public async Task<DownloadDocumentResult> Handle(DownloadDocumentQuery request, CancellationToken cancellationToken)
    {
        var document = await dbContext.Documents
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException($"Document with id '{request.Id}' was not found.");

        var fileStream = await fileStorageService.GetFileAsync(document.FilePath, cancellationToken);

        return new DownloadDocumentResult(fileStream, document.FileName, document.ContentType);
    }
}
