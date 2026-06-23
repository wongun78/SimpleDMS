using SimpleDMS.Domain.Common;

namespace SimpleDMS.Domain.Entities;

public sealed class DocumentVersion : BaseEntity
{
    public Guid DocumentId { get; set; }
    public int VersionNumber { get; set; }
    public string FileName { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string FilePath { get; set; } = string.Empty;

    public Document Document { get; set; } = null!;
}
