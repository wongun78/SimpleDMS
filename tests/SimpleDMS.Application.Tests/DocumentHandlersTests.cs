using System.Text;
using Microsoft.EntityFrameworkCore;
using SimpleDMS.Application.Common.Exceptions;
using SimpleDMS.Application.Features.Documents.Delete;
using SimpleDMS.Application.Features.Documents.Upload;
using SimpleDMS.Application.Features.Documents.UploadVersion;
using SimpleDMS.Domain.Entities;
using Xunit;

namespace SimpleDMS.Application.Tests;

public sealed class DocumentHandlersTests
{
    [Fact]
    public async Task UploadDocument_CreatesDocumentAndReturnsDto()
    {
        var userId = Guid.NewGuid();
        var currentUser = new TestCurrentUser(userId);
        await using var dbContext = TestDbContextFactory.Create(currentUser);
        var fileStorageService = new InMemoryFileStorageService();

        var handler = new UploadDocumentCommandHandler(dbContext, fileStorageService, currentUser);
        await using var fileStream = new MemoryStream(Encoding.UTF8.GetBytes("sample"));

        var result = await handler.Handle(new UploadDocumentCommand(
            "Project Plan",
            "Initial upload",
            "plan.txt",
            fileStream.Length,
            "text/plain",
            fileStream),
            CancellationToken.None);

        var document = await dbContext.Documents.AsNoTracking().FirstAsync();

        Assert.Equal("Project Plan", result.Title);
        Assert.Equal(document.Id, result.Id);
        Assert.Equal(1, document.Version);
        Assert.Equal(userId, document.CreatedBy);
    }

    [Fact]
    public async Task DeleteDocument_SoftDeletesWhenOwner()
    {
        var userId = Guid.NewGuid();
        var currentUser = new TestCurrentUser(userId);
        await using var dbContext = TestDbContextFactory.Create(currentUser);

        var document = new Document
        {
            Title = "Spec",
            Description = "Draft",
            FileName = "spec.txt",
            FileSize = 12,
            ContentType = "text/plain",
            FilePath = "spec.txt",
            Version = 1
        };

        dbContext.Documents.Add(document);
        await dbContext.SaveChangesAsync();

        var handler = new DeleteDocumentCommandHandler(dbContext, currentUser);

        await handler.Handle(new DeleteDocumentCommand(document.Id), CancellationToken.None);

        var deleted = await dbContext.Documents
            .IgnoreQueryFilters()
            .FirstAsync(d => d.Id == document.Id);

        Assert.True(deleted.IsDeleted);
        Assert.NotNull(deleted.DeletedAt);
    }

    [Fact]
    public async Task DeleteDocument_ThrowsWhenNotOwner()
    {
        var ownerId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var databaseName = Guid.NewGuid().ToString();

        await using (var ownerContext = TestDbContextFactory.Create(new TestCurrentUser(ownerId), databaseName))
        {
            ownerContext.Documents.Add(new Document
            {
                Title = "Runbook",
                Description = "Ops",
                FileName = "runbook.txt",
                FileSize = 12,
                ContentType = "text/plain",
                FilePath = "runbook.txt",
                Version = 1
            });

            await ownerContext.SaveChangesAsync();
        }

        await using var actorContext = TestDbContextFactory.Create(new TestCurrentUser(actorId), databaseName);
        var handler = new DeleteDocumentCommandHandler(actorContext, new TestCurrentUser(actorId));

        var documentId = await actorContext.Documents.Select(d => d.Id).FirstAsync();

        await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
            handler.Handle(new DeleteDocumentCommand(documentId), CancellationToken.None));
    }

    [Fact]
    public async Task UploadDocumentVersion_CreatesHistoryAndIncrementsVersion()
    {
        var userId = Guid.NewGuid();
        var currentUser = new TestCurrentUser(userId);
        await using var dbContext = TestDbContextFactory.Create(currentUser);
        var fileStorageService = new InMemoryFileStorageService();

        var document = new Document
        {
            Title = "Design",
            Description = "First draft",
            FileName = "design-v1.txt",
            FileSize = 10,
            ContentType = "text/plain",
            FilePath = "design-v1.txt",
            Version = 1
        };

        dbContext.Documents.Add(document);
        await dbContext.SaveChangesAsync();

        var handler = new UploadDocumentVersionCommandHandler(dbContext, fileStorageService, currentUser);
        await using var newStream = new MemoryStream(Encoding.UTF8.GetBytes("updated"));

        var result = await handler.Handle(new UploadDocumentVersionCommand(
            document.Id,
            "design-v2.txt",
            newStream.Length,
            "text/plain",
            newStream),
            CancellationToken.None);

        var updatedDocument = await dbContext.Documents.AsNoTracking().FirstAsync();
        var version = await dbContext.DocumentVersions.AsNoTracking().FirstAsync();

        Assert.Equal(2, updatedDocument.Version);
        Assert.Equal(document.Id, result.Id);
        Assert.Equal(1, version.VersionNumber);
        Assert.Equal("design-v1.txt", version.FileName);
    }
}
