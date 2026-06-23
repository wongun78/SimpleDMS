using Microsoft.EntityFrameworkCore;
using SimpleDMS.Application.Common.Interfaces;
using SimpleDMS.Infrastructure.Persistence;

namespace SimpleDMS.Application.Tests;

internal static class TestDbContextFactory
{
    public static AppDbContext Create(ICurrentUser currentUser, string? databaseName = null)
    {
        var name = databaseName ?? Guid.NewGuid().ToString();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(name)
            .Options;

        return new AppDbContext(options, currentUser);
    }
}

internal sealed class TestCurrentUser(Guid? userId, string? role = null) : ICurrentUser
{
    public Guid? UserId { get; } = userId;
    public string? Role { get; } = role;
}

internal sealed class InMemoryFileStorageService : IFileStorageService
{
    private readonly Dictionary<string, byte[]> _files = new(StringComparer.OrdinalIgnoreCase);

    public Task<string> SaveFileAsync(Stream stream, string fileName, CancellationToken cancellationToken = default)
    {
        var key = $"{Guid.NewGuid()}_{fileName}";
        using var memoryStream = new MemoryStream();
        stream.CopyTo(memoryStream);
        _files[key] = memoryStream.ToArray();

        return Task.FromResult(key);
    }

    public Task<Stream> GetFileAsync(string filePath, CancellationToken cancellationToken = default)
    {
        if (!_files.TryGetValue(filePath, out var data))
        {
            throw new FileNotFoundException($"File not found: {filePath}");
        }

        Stream stream = new MemoryStream(data, writable: false);
        return Task.FromResult(stream);
    }

    public Task DeleteFileAsync(string filePath, CancellationToken cancellationToken = default)
    {
        _files.Remove(filePath);
        return Task.CompletedTask;
    }
}
