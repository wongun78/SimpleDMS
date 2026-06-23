# 📦 Phân tích dự án SimpleDMS — Dành cho người mới

---

## 🎯 Dự án này làm gì?

**SimpleDMS** là một hệ thống **quản lý tài liệu** (Document Management System). Nó cho phép người dùng:

- 📤 **Upload** (tải lên) file PDF, Word, Excel, ảnh...
- 📋 **Xem danh sách** file đã upload
- 📥 **Download** (tải về) file
- 🗑️ **Xóa mềm** file (file vẫn còn trong database, chỉ bị ẩn đi)
- ♻️ **Khôi phục** file đã xóa
- 📜 **Lưu lịch sử version** — upload file mới → tự động tạo phiên bản cũ vào lịch sử
- 🔐 **Đăng ký / Đăng nhập** với tài khoản, bảo mật bằng JWT token

---

## 🏗️ Kiến trúc tổng thể — "Clean Architecture"

Hãy tưởng tượng dự án như một **hành tinh** với nhiều lớp vỏ:

```
        ┌──────────────────────────────┐
        │           API Layer          │  ← Người dùng giao tiếp ở đây
        │   (SimpleDMS.Api)            │    (HTTP Request/Response)
        ├──────────────────────────────┤
        │      Application Layer       │  ← Xử lý business logic
        │   (SimpleDMS.Application)    │    (Các "lệnh" và "truy vấn")
        ├──────────────────────────────┤
        │    Infrastructure Layer      │  ← Kết nối với thế giới bên ngoài
        │  (SimpleDMS.Infrastructure)  │    (Database, File Storage, JWT)
        ├──────────────────────────────┤
        │        Domain Layer          │  ← Trái tim của hệ thống
        │     (SimpleDMS.Domain)       │    (Dữ liệu thuần túy)
        └──────────────────────────────┘
```

### Quy tắc vàng:
> 🏹 **Mũi tên chỉ đi vào trong** — Lớp ngoài biết về lớp trong, nhưng lớp trong **không được biết** về lớp ngoài.
>
> Ví dụ: Domain **không được** import code từ Database, API, hay bất cứ gì bên ngoài.

---

## 📂 Phân tích từng Layer

---

### 1️⃣ Domain Layer — "Trái tim"

**Vị trí:** `src/SimpleDMS.Domain/`

Đây là nơi định nghĩa **dữ liệu thuần túy** — không phụ thuộc vào bất cứ thứ gì bên ngoài.

#### 📄 BaseEntity.cs — "Bản thiết kế gốc"

```csharp
public abstract class BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();  // ID duy nhất (như UUID)
    public DateTimeOffset CreatedAt { get; set; }    // Ngày tạo
    public DateTimeOffset? UpdatedAt { get; set; }   // Ngày cập nhật (? = có thể null)
    public Guid? CreatedBy { get; set; }             // Ai tạo
    public Guid? UpdatedBy { get; set; }             // Ai sửa
    public bool IsDeleted { get; set; }              // Đã xóa chưa?
    public DateTimeOffset? DeletedAt { get; set; }   // Xóa lúc nào
}
```

> 💡 **Giải thích:** `abstract` = "bản thiết kế trừu tượng" — không thể tạo trực tiếp, chỉ dùng để **kế thừa**. Mọi entity đều kế thừa từ đây → tự động có đầy đủ audit fields.

#### 👤 User.cs — Người dùng

```csharp
public sealed class User : BaseEntity  // ":" = kế thừa từ BaseEntity
{
    public string Email { get; set; }        // Email
    public string PasswordHash { get; set; } // Mật khẩu đã được mã hóa (KHÔNG lưu raw)
    public string FullName { get; set; }     // Họ tên
    public UserRole Role { get; set; }       // Vai trò: Admin hoặc User
}
```

#### 📄 Document.cs — Tài liệu

```csharp
public sealed class Document : BaseEntity
{
    public string Title { get; set; }       // Tiêu đề
    public string? Description { get; set; } // Mô tả (có thể để trống)
    public string FileName { get; set; }    // Tên file gốc (vd: "report.pdf")
    public long FileSize { get; set; }      // Dung lượng (byte)
    public string ContentType { get; set; } // Loại file (vd: "application/pdf")
    public string FilePath { get; set; }    // Đường dẫn file thực trên server
    public int Version { get; set; } = 1;  // Phiên bản hiện tại
    
    // Navigation: 1 Document có nhiều DocumentVersion
    public ICollection<DocumentVersion> Versions { get; set; }
}
```

#### 📜 DocumentVersion.cs — Lịch sử phiên bản

```csharp
public sealed class DocumentVersion : BaseEntity
{
    public Guid DocumentId { get; set; }    // Thuộc Document nào?
    public int VersionNumber { get; set; }  // Số phiên bản (1, 2, 3...)
    public string FileName { get; set; }    // Tên file của phiên bản đó
    public long FileSize { get; set; }      // Dung lượng
    public string FilePath { get; set; }    // Đường dẫn file phiên bản cũ
    
    public Document Document { get; set; }  // Liên kết ngược lại Document
}
```

---

### 2️⃣ Application Layer — "Bộ não"

**Vị trí:** `src/SimpleDMS.Application/`

Đây là nơi chứa toàn bộ **business logic** (quy tắc nghiệp vụ). Sử dụng pattern **CQRS + MediatR**.

#### 🔄 CQRS là gì?

**CQRS = Command Query Responsibility Segregation** — Tách biệt "lệnh thay đổi dữ liệu" và "lệnh đọc dữ liệu":

```
         ┌─────────────────────────────────────────┐
         │              MediatR (Trung gian)        │
         └──────────┬──────────────────┬────────────┘
                    │                  │
              ┌─────▼──────┐    ┌──────▼─────┐
              │  COMMAND   │    │   QUERY    │
              │ (Thay đổi) │    │  (Đọc)    │
              └─────┬──────┘    └──────┬─────┘
                    │                  │
              ┌─────▼──────┐    ┌──────▼─────┐
              │  Handler   │    │  Handler   │
              │ (Xử lý)   │    │ (Xử lý)   │
              └────────────┘    └────────────┘
```

#### Ví dụ: Upload Document

```csharp
// 1. REQUEST — Bao gồm dữ liệu cần thiết
public sealed record UploadDocumentCommand(
    string Title,         // Tiêu đề
    string? Description,  // Mô tả
    string FileName,      // Tên file
    long FileSize,        // Dung lượng
    string ContentType,   // Loại file
    Stream FileStream)    // Nội dung file thực sự
    : IRequest<DocumentDto>;  // Sẽ trả về DocumentDto

// 2. HANDLER — Người xử lý
public sealed class UploadDocumentCommandHandler : IRequestHandler<...>
{
    public async Task<DocumentDto> Handle(UploadDocumentCommand request, ...)
    {
        // B1: Lưu file vào storage
        var filePath = await fileStorageService.SaveFileAsync(...);
        
        // B2: Tạo entity trong DB
        var document = new Document { Title = request.Title, ... };
        dbContext.Documents.Add(document);
        await dbContext.SaveChangesAsync();
        
        // B3: Trả về DTO (dữ liệu phản hồi)
        return new DocumentDto(...);
    }
}
```

#### 🛡️ Validation Pipeline — "Người gác cổng"

```
API Request → [ValidationBehavior] → Handler → Response
              ↑
              Tự động validate TRƯỚC KHI vào Handler
              Nếu sai → ném lỗi ngay, không vào Handler
```

Ví dụ validator:

```csharp
public sealed class UploadDocumentCommandValidator : AbstractValidator<UploadDocumentCommand>
{
    public UploadDocumentCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(500);
        RuleFor(x => x.FileSize)
            .GreaterThan(0)
            .LessThanOrEqualTo(50 * 1024 * 1024)  // Tối đa 50MB
            .WithMessage("File size must not exceed 50MB.");
    }
}
```

#### 🔌 Interfaces — "Hợp đồng"

Application Layer định nghĩa **hợp đồng** (interface) — nói "tôi cần một thứ làm được X", nhưng **không quan tâm** ai làm, làm bằng cách nào:

```csharp
// "Tôi cần một dịch vụ lưu file"
public interface IFileStorageService
{
    Task<string> SaveFileAsync(Stream stream, string fileName, ...);
    Task<Stream> GetFileAsync(string filePath, ...);
    Task DeleteFileAsync(string filePath, ...);
}

// "Tôi cần biết user hiện tại là ai"
public interface ICurrentUser
{
    Guid? UserId { get; }
    string? Role { get; }
}
```

---

### 3️⃣ Infrastructure Layer — "Tay chân"

**Vị trí:** `src/SimpleDMS.Infrastructure/`

Đây là nơi **thực sự thực hiện** những gì Application yêu cầu: kết nối database, lưu file, tạo JWT...

#### 🗄️ AppDbContext.cs — Kết nối Database

```csharp
public sealed class AppDbContext : DbContext, IApplicationDbContext
{
    // Các "bảng" trong database
    public DbSet<User> Users => Set<User>();
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<DocumentVersion> DocumentVersions => Set<DocumentVersion>();

    // Override SaveChanges — tự động thêm audit fields
    public override Task<int> SaveChangesAsync(...)
    {
        var now = DateTimeOffset.UtcNow;
        
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;    // Tự động set ngày tạo
                entry.Entity.CreatedBy = actorId; // Tự động set người tạo
            }
            // ...
        }
        return base.SaveChangesAsync(cancellationToken);
    }
}
```

#### 🔍 Soft Delete Filter — "Tự động ẩn bản ghi đã xóa"

```csharp
// Thay vì xóa khỏi DB, chỉ đặt IsDeleted = true
// EF Core tự động thêm "WHERE IsDeleted = false" vào MỌI query!
private static void ApplySoftDeleteFilters(ModelBuilder modelBuilder)
{
    // Với mỗi entity kế thừa BaseEntity...
    foreach (var entityType in softDeleteEntityTypes)
    {
        // Thêm filter: chỉ lấy record chưa bị xóa
        modelBuilder.Entity(entityType.ClrType).HasQueryFilter(
            lambda /* = entity => entity.IsDeleted == false */);
    }
}
```

> 💡 Nhờ vậy, khi gọi `dbContext.Documents.ToList()` → tự động chỉ lấy document chưa bị xóa!

#### 🔐 JwtTokenGenerator.cs — Tạo "thẻ bài" xác thực

```
Người dùng Login thành công
          ↓
  Server tạo JWT Token
  (Chứa: UserId, Email, Role, Hết hạn lúc...)
          ↓
  Server ký token bằng "chìa khóa bí mật"
          ↓
  Gửi token về cho client
          ↓
  Client gửi token trong mỗi request tiếp theo
  → Server verify → xác nhận danh tính
```

#### 📁 LocalFileStorageService.cs — Lưu file thực tế

```csharp
public async Task<string> SaveFileAsync(Stream stream, string fileName, ...)
{
    // Tạo tên file unique: "abc123_report.pdf" (tránh trùng tên)
    var uniqueFileName = $"{Guid.NewGuid()}_{fileName}";
    var filePath = Path.Combine(basePath, uniqueFileName);
    
    // Ghi file vào đĩa
    await using var fileStream = new FileStream(filePath, FileMode.Create);
    await stream.CopyToAsync(fileStream);
    
    return uniqueFileName; // Trả về tên để lưu vào DB
}
```

> 💡 Vì dùng interface `IFileStorageService`, sau này muốn chuyển sang **Azure Blob Storage** → chỉ cần tạo class mới implement interface đó, không cần đổi code Application!

---

### 4️⃣ API Layer — "Mặt tiền"

**Vị trí:** `src/SimpleDMS.Api/`

Đây là nơi **người dùng (hoặc app frontend)** giao tiếp với hệ thống qua HTTP.

#### 🚦 Luồng Request hoàn chỉnh

```
Client gửi: POST /api/documents (kèm file)
                │
                ▼
        GlobalExceptionMiddleware
        (bắt lỗi toàn cục)
                │
                ▼
        JWT Authentication
        (kiểm tra token hợp lệ?)
                │
                ▼
        Authorization
        (có quyền không?)
                │
                ▼
        DocumentEndpoints.UploadAsync()
        (nhận request, gọi MediatR)
                │
                ▼
        ValidationBehavior
        (validate dữ liệu)
                │
                ▼
        UploadDocumentCommandHandler
        (lưu file + tạo DB record)
                │
                ▼
        Trả về: 201 Created + DocumentDto
```

#### 📡 DocumentEndpoints.cs — Các endpoint

```csharp
// POST /api/documents — Upload file
private static async Task<IResult> UploadAsync(
    IFormFile file,           // File được upload
    [FromForm] string title,  // Tiêu đề từ form
    ISender sender,           // MediatR sender
    ...)
{
    await using var stream = file.OpenReadStream();
    
    var result = await sender.Send(new UploadDocumentCommand(
        title, description, file.FileName, file.Length, file.ContentType, stream));
    
    return Results.Created($"/api/documents/{result.Id}", 
        ApiResponse<object>.Ok(result, "Document uploaded."));
}
```

#### 📦 ApiResponse — Format phản hồi chuẩn

Mọi response đều có cùng format:

```json
{
  "success": true,
  "data": { "id": "...", "title": "Report Q1", ... },
  "message": "Document uploaded.",
  "errors": null
}
```

Khi lỗi:
```json
{
  "success": false,
  "data": null,
  "message": "Validation failed.",
  "errors": ["Title is required", "File size must not exceed 50MB."]
}
```

---

## 🔄 Luồng Versioning — "Tự động tạo lịch sử"

```
Document hiện tại: version=2, file="report-v2.pdf"

User upload file mới "report-v3.pdf"
                │
                ▼
    UploadDocumentVersionCommand
                │
                ▼
    1. Lưu version hiện tại vào lịch sử:
       DocumentVersion { VersionNumber=2, FileName="report-v2.pdf" }
                │
                ▼
    2. Upload file mới lên storage
                │
                ▼
    3. Cập nhật Document:
       { version=3, fileName="report-v3.pdf" }
                │
                ▼
    Document bây giờ: version=3
    Lịch sử: [version=1, version=2]
```

---

## 🧪 Unit Tests — "Kiểm tra tự động"

```
tests/SimpleDMS.Application.Tests/
├── TestHelpers.cs          # Công cụ hỗ trợ test
└── DocumentHandlersTests.cs # 4 test cases
```

| Test | Kịch bản kiểm tra |
|---|---|
| `UploadDocument_CreatesDocumentAndReturnsDto` | Upload file → document được tạo đúng không? |
| `DeleteDocument_SoftDeletesWhenOwner` | Creator xóa → IsDeleted=true, có DeletedAt không? |
| `DeleteDocument_ThrowsWhenNotOwner` | Người khác xóa → phải ném lỗi ForbiddenAccess |
| `UploadDocumentVersion_CreatesHistoryAndIncrementsVersion` | Upload version mới → version tăng, history được lưu |

---

## 🗺️ Dependency Map — "Ai phụ thuộc vào ai"

```
                         ┌──────────┐
                         │  Domain  │
                         │ (không   │
                         │  phụ    │
                         │  thuộc) │
                         └────▲─────┘
                              │
              ┌───────────────┤
              │               │
       ┌──────┴──────┐ ┌──────┴──────┐
       │ Application │ │    Api      │
       │             │ │  (dùng     │
       │ (dùng Domain│ │ Application │
       │ Interfaces) │ │ & Infra)   │
       └──────▲──────┘ └─────────────┘
              │
       ┌──────┴──────┐
       │Infrastructure│
       │ (implement   │
       │ interfaces   │
       │ từ App)      │
       └─────────────┘
```

---

## 🎓 Tổng kết — Tại sao kiến trúc này tốt?

| Vấn đề | Giải pháp |
|---|---|
| Code rối, khó bảo trì | Clean Architecture tách layers rõ ràng |
| Business logic lẫn vào database code | CQRS tách Commands/Queries ra Handler riêng |
| Validate quên | FluentValidation Pipeline tự động validate |
| Khó test | Dùng Interface → dễ mock trong unit test |
| Muốn đổi DB/Storage | Chỉ đổi Infrastructure, Application không thay đổi |
| Xóa nhầm data | Soft Delete → data vẫn còn, có thể restore |
| Quên ghi log ai sửa | BaseEntity + SaveChangesAsync tự động audit |
