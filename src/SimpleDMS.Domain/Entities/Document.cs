using SimpleDMS.Domain.Common;

namespace SimpleDMS.Domain.Entities;

public sealed class Document : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string FileName { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string ContentType { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public int Version { get; set; } = 1;

    public ICollection<DocumentVersion> Versions { get; set; } = new List<DocumentVersion>();
}
