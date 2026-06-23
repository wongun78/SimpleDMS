using MediatR;
using Microsoft.AspNetCore.Mvc;
using SimpleDMS.Api.Common;
using SimpleDMS.Application.Features.Documents.Delete;
using SimpleDMS.Application.Features.Documents.Download;
using SimpleDMS.Application.Features.Documents.GetById;
using SimpleDMS.Application.Features.Documents.GetList;
using SimpleDMS.Application.Features.Documents.GetVersions;
using SimpleDMS.Application.Features.Documents.Restore;
using SimpleDMS.Application.Features.Documents.Upload;
using SimpleDMS.Application.Features.Documents.UploadVersion;

namespace SimpleDMS.Api.Features.Documents;

public static class DocumentEndpoints
{
    public static IEndpointRouteBuilder MapDocumentEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/documents")
            .WithTags("Documents")
            .RequireAuthorization();

        group.MapPost("/", UploadAsync).DisableAntiforgery();
        group.MapGet("/", GetListAsync);
        group.MapGet("/{id:guid}", GetByIdAsync);
        group.MapGet("/{id:guid}/download", DownloadAsync);
        group.MapDelete("/{id:guid}", DeleteAsync);
        group.MapPost("/{id:guid}/restore", RestoreAsync);
        group.MapPut("/{id:guid}/upload", UploadVersionAsync).DisableAntiforgery();
        group.MapGet("/{id:guid}/versions", GetVersionsAsync);

        return endpoints;
    }

    private static async Task<IResult> UploadAsync(
        IFormFile file,
        [FromForm] string title,
        [FromForm] string? description,
        ISender sender,
        CancellationToken cancellationToken)
    {
        await using var stream = file.OpenReadStream();

        var result = await sender.Send(new UploadDocumentCommand(
            title,
            description,
            file.FileName,
            file.Length,
            file.ContentType,
            stream), cancellationToken);

        return Results.Created($"/api/documents/{result.Id}", ApiResponse<object>.Ok(result, "Document uploaded."));
    }

    private static async Task<IResult> GetListAsync(
        [FromQuery] string? search,
        [FromQuery] int page,
        [FromQuery] int pageSize,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var effectivePage = page <= 0 ? 1 : page;
        var effectivePageSize = pageSize <= 0 ? 10 : pageSize > 100 ? 100 : pageSize;

        var result = await sender.Send(
            new GetDocumentsQuery(search, effectivePage, effectivePageSize),
            cancellationToken);

        return Results.Ok(ApiResponse<object>.Ok(result, "Documents retrieved."));
    }

    private static async Task<IResult> GetByIdAsync(
        Guid id,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetDocumentByIdQuery(id), cancellationToken);
        return Results.Ok(ApiResponse<object>.Ok(result, "Document retrieved."));
    }

    private static async Task<IResult> DownloadAsync(
        Guid id,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new DownloadDocumentQuery(id), cancellationToken);
        return Results.File(result.FileStream, result.ContentType, result.FileName);
    }

    private static async Task<IResult> DeleteAsync(
        Guid id,
        ISender sender,
        CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteDocumentCommand(id), cancellationToken);
        return Results.Ok(ApiResponse<object>.Ok(null, "Document deleted."));
    }

    private static async Task<IResult> RestoreAsync(
        Guid id,
        ISender sender,
        CancellationToken cancellationToken)
    {
        await sender.Send(new RestoreDocumentCommand(id), cancellationToken);
        return Results.Ok(ApiResponse<object>.Ok(null, "Document restored."));
    }

    private static async Task<IResult> UploadVersionAsync(
        Guid id,
        IFormFile file,
        ISender sender,
        CancellationToken cancellationToken)
    {
        await using var stream = file.OpenReadStream();

        var result = await sender.Send(new UploadDocumentVersionCommand(
            id,
            file.FileName,
            file.Length,
            file.ContentType,
            stream), cancellationToken);

        return Results.Ok(ApiResponse<object>.Ok(result, "New version uploaded."));
    }

    private static async Task<IResult> GetVersionsAsync(
        Guid id,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetDocumentVersionsQuery(id), cancellationToken);
        return Results.Ok(ApiResponse<object>.Ok(result, "Document versions retrieved."));
    }
}
