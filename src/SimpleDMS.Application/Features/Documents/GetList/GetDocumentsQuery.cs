using MediatR;
using Microsoft.EntityFrameworkCore;
using SimpleDMS.Application.Common.Interfaces;
using SimpleDMS.Application.Common.Models;
using SimpleDMS.Application.Features.Documents.Common;

namespace SimpleDMS.Application.Features.Documents.GetList;

public sealed record GetDocumentsQuery(
    string? Search,
    int Page = 1,
    int PageSize = 10) : IRequest<PagedResult<DocumentDto>>;

public sealed class GetDocumentsQueryHandler(
    IApplicationDbContext dbContext)
    : IRequestHandler<GetDocumentsQuery, PagedResult<DocumentDto>>
{
    public async Task<PagedResult<DocumentDto>> Handle(GetDocumentsQuery request, CancellationToken cancellationToken)
    {
        var query = dbContext.Documents.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim().ToLower();
            query = query.Where(d =>
                d.Title.ToLower().Contains(search) ||
                (d.Description != null && d.Description.ToLower().Contains(search)) ||
                d.FileName.ToLower().Contains(search));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(d => d.CreatedAt)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(d => new DocumentDto(
                d.Id,
                d.Title,
                d.Description,
                d.FileName,
                d.FileSize,
                d.ContentType,
                d.Version,
                d.CreatedBy,
                d.CreatedAt,
                d.UpdatedAt))
            .ToListAsync(cancellationToken);

        return new PagedResult<DocumentDto>(items, totalCount, request.Page, request.PageSize);
    }
}
