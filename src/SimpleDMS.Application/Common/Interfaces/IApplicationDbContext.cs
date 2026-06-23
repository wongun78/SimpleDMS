using SimpleDMS.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace SimpleDMS.Application.Common.Interfaces;

public interface IApplicationDbContext
{
    DbSet<User> Users { get; }
    DbSet<Document> Documents { get; }
    DbSet<DocumentVersion> DocumentVersions { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
