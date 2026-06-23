# SimpleDMS - Document Management System Implementation Plan

Triển khai hệ thống quản lý tài liệu theo Clean Architecture 4 layers, sử dụng cùng patterns từ dự án AttendancePro (Minimal API, MediatR CQRS, FluentValidation, soft-delete, audit fields).

## User Review Required

> [!IMPORTANT]
> **Database choice**: Spec ghi SQL Server hoặc PostgreSQL. Plan này dùng **SQL Server** (phù hợp luyện tập đa dạng so với AttendancePro đang dùng PostgreSQL). Nếu muốn dùng PostgreSQL, hãy cho biết.

> [!IMPORTANT]
> **File storage**: Phase 1-3 lưu file local vào thư mục `wwwroot/uploads`. Tạo sẵn abstraction `IFileStorageService` để sau này dễ chuyển sang Azure Blob Storage.

> [!IMPORTANT]
> **.NET version**: Hệ thống cài .NET 10 SDK, nhưng spec yêu cầu .NET 8. Plan sẽ target **net8.0** theo spec. Nếu muốn dùng .NET 10, hãy cho biết.

## Open Questions

> [!NOTE]
> **Seeding data**: Có cần tạo sẵn Admin user seed khi chạy migration lần đầu không? Plan hiện tại sẽ tạo `DatabaseInitializer` với seed Admin mặc định.

> [!NOTE]
> **Redis**: AttendancePro sử dụng Redis cho refresh token và rate limiting. SimpleDMS là practice project nên plan sẽ **không dùng Redis** - lưu refresh token trong DB, không rate limiting. OK không?

---

## Cấu trúc Solution

```
SimpleDMS/
├── SimpleDMS.sln
├── src/
│   ├── SimpleDMS.Domain/           # Entities, Enums, Common
│   ├── SimpleDMS.Application/      # CQRS, Interfaces, Behaviors, DTOs
│   ├── SimpleDMS.Infrastructure/   # EF Core, JWT, File Storage, Security
│   └── SimpleDMS.Api/              # Minimal API Endpoints, Middleware
└── tests/
    └── SimpleDMS.Application.Tests/ # xUnit tests
```

---

## Phase 1: Project Setup & Clean Architecture Foundation

### Domain Layer

#### [NEW] [SimpleDMS.Domain.csproj](file:///Users/wongun78/Vault/projects/SimpleDMS/src/SimpleDMS.Domain/SimpleDMS.Domain.csproj)
- Target `net8.0`, không dependencies

#### [NEW] Common/BaseEntity.cs
- `Id` (Guid), `CreatedAt`, `UpdatedAt` (DateTimeOffset), `CreatedBy`, `UpdatedBy` (Guid?), `IsDeleted` (bool), `DeletedAt` (DateTimeOffset?)
- Pattern giống AttendancePro nhưng thêm `DeletedAt` theo spec

#### [NEW] Enums/UserRole.cs
```csharp
public enum UserRole { Admin, User }
```

#### [NEW] Entities/User.cs
| Property | Type |
|---|---|
| Email | string |
| PasswordHash | string |
| FullName | string |
| Role | UserRole |

#### [NEW] Entities/Document.cs
| Property | Type |
|---|---|
| Title | string |
| Description | string? |
| FileName | string |
| FileSize | long |
| ContentType | string |
| FilePath | string |
| Version | int (default 1) |
| CreatedBy | Guid |

#### [NEW] Entities/DocumentVersion.cs
| Property | Type |
|---|---|
| DocumentId | Guid |
| VersionNumber | int |
| FileName | string |
| FileSize | long |
| FilePath | string |
| Document | Document (navigation) |

#### [NEW] Exceptions/DomainException.cs
- Base exception class cho Domain layer

---

### Application Layer

#### [NEW] [SimpleDMS.Application.csproj](file:///Users/wongun78/Vault/projects/SimpleDMS/src/SimpleDMS.Application/SimpleDMS.Application.csproj)
- Dependencies: `MediatR`, `FluentValidation`, `FluentValidation.DependencyInjectionExtensions`, `Microsoft.EntityFrameworkCore` (chỉ cho DbSet/IQueryable)

#### [NEW] DependencyInjection.cs
- Register MediatR, FluentValidation, ValidationBehavior pipeline

#### [NEW] Common/Interfaces/IApplicationDbContext.cs
```csharp
public interface IApplicationDbContext
{
    DbSet<User> Users { get; }
    DbSet<Document> Documents { get; }
    DbSet<DocumentVersion> DocumentVersions { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
```

#### [NEW] Common/Interfaces/ICurrentUser.cs
```csharp
public interface ICurrentUser
{
    Guid? UserId { get; }
    string? Role { get; }
}
```

#### [NEW] Common/Interfaces/IPasswordHasher.cs
#### [NEW] Common/Interfaces/IJwtTokenGenerator.cs
#### [NEW] Common/Interfaces/IFileStorageService.cs
```csharp
public interface IFileStorageService
{
    Task<string> SaveFileAsync(Stream stream, string fileName, CancellationToken ct);
    Task<Stream> GetFileAsync(string filePath, CancellationToken ct);
    Task DeleteFileAsync(string filePath, CancellationToken ct);
}
```

#### [NEW] Common/Behaviors/ValidationBehavior.cs
- Pipeline behavior giống AttendancePro

#### [NEW] Common/Exceptions/
- `NotFoundException.cs`, `BadRequestException.cs`, `ForbiddenAccessException.cs`, `ConflictException.cs`

#### [NEW] Common/Models/PagedResult.cs

---

### Infrastructure Layer

#### [NEW] [SimpleDMS.Infrastructure.csproj](file:///Users/wongun78/Vault/projects/SimpleDMS/src/SimpleDMS.Infrastructure/SimpleDMS.Infrastructure.csproj)
- Dependencies: `Microsoft.EntityFrameworkCore.SqlServer`, `Microsoft.AspNetCore.Authentication.JwtBearer`, `BCrypt.Net-Next`

#### [NEW] DependencyInjection.cs
- Register DbContext, ICurrentUser, IPasswordHasher, IJwtTokenGenerator, IFileStorageService

#### [NEW] Persistence/AppDbContext.cs
- Implement `IApplicationDbContext`
- Override `SaveChangesAsync` cho audit fields + soft delete conversion (giống AttendancePro)
- `ApplySoftDeleteFilters` trong `OnModelCreating` (giống AttendancePro)
- `ApplyConfigurationsFromAssembly`

#### [NEW] Persistence/AppDbContextFactory.cs
- `IDesignTimeDbContextFactory<AppDbContext>` cho migrations

#### [NEW] Persistence/Configurations/
- `AuditableEntityConfiguration<T>` - base abstract config
- `UserConfiguration.cs` - index trên Email (unique)
- `DocumentConfiguration.cs` - index trên Title, relationship với DocumentVersions
- `DocumentVersionConfiguration.cs` - FK tới Document

#### [NEW] Persistence/DatabaseInitializer.cs
- Auto migrate + seed Admin user

#### [NEW] Security/CurrentUser.cs
- Implement `ICurrentUser` từ HttpContext claims

#### [NEW] Security/PasswordHasher.cs
- BCrypt hash/verify

#### [NEW] Security/JwtTokenGenerator.cs
- Generate JWT access token

#### [NEW] Storage/LocalFileStorageService.cs
- Implement `IFileStorageService` - lưu file vào `wwwroot/uploads`

#### [NEW] Options/JwtOptions.cs
- Config class cho JWT settings

---

### Api Layer

#### [NEW] [SimpleDMS.Api.csproj](file:///Users/wongun78/Vault/projects/SimpleDMS/src/SimpleDMS.Api/SimpleDMS.Api.csproj)
- Dependencies: project references tới Application + Infrastructure, `Swashbuckle.AspNetCore`

#### [NEW] Program.cs
- Configure services: AddApplication, AddInfrastructure
- JWT Authentication + Authorization
- Swagger with JWT support
- Global Exception Middleware
- Health Check
- Map Endpoints
- DatabaseInitializer

#### [NEW] Common/ApiResponse.cs
- Giống pattern AttendancePro

#### [NEW] Middleware/GlobalExceptionMiddleware.cs
- Handle ValidationException, NotFoundException, ForbiddenAccessException, etc.

#### [NEW] appsettings.json / appsettings.Development.json

---

## Phase 2: Authentication & Document CRUD

### Application Layer - Features

#### [NEW] Features/Auth/
| Feature | Type | File |
|---|---|---|
| Register | Command | `Register/RegisterCommand.cs` + `RegisterCommandValidator.cs` |
| Login | Command | `Login/LoginCommand.cs` + `LoginCommandValidator.cs` |

- **Register**: Tạo user, hash password, trả JWT
- **Login**: Verify credentials, trả JWT
- **Common/AuthResultDto.cs**: AccessToken, ExpiresAt, User info

#### [NEW] Features/Documents/
| Feature | Type | File |
|---|---|---|
| Upload | Command | `Upload/UploadDocumentCommand.cs` + Validator |
| GetList | Query | `GetList/GetDocumentsQuery.cs` (search + pagination) |
| GetById | Query | `GetById/GetDocumentByIdQuery.cs` |
| Download | Query | `Download/DownloadDocumentQuery.cs` |
| Delete | Command | `Delete/DeleteDocumentCommand.cs` (soft delete) |
| Restore | Command | `Restore/RestoreDocumentCommand.cs` |

- **Upload**: Nhận file stream + metadata → save file qua IFileStorageService → tạo Document entity
- **GetList**: Hỗ trợ search theo title, pagination (page, pageSize)
- **Download**: Trả file stream + content type
- **Delete**: Soft delete, chỉ creator mới được xóa
- **Restore**: Restore soft-deleted document, chỉ creator

#### [NEW] Features/Documents/Common/DocumentDto.cs
- DTO cho response

### Api Layer - Endpoints

#### [NEW] Features/Auth/AuthEndpoints.cs
```
POST /api/auth/register
POST /api/auth/login
```

#### [NEW] Features/Documents/DocumentEndpoints.cs
```
POST   /api/documents          (Upload - multipart/form-data)
GET    /api/documents          (List + search + pagination)
GET    /api/documents/{id}     (Get detail)
GET    /api/documents/{id}/download  (Download file)
DELETE /api/documents/{id}     (Soft delete)
POST   /api/documents/{id}/restore   (Restore)
```

---

## Phase 3: Versioning & Business Logic

### Application Layer

#### [NEW] Features/Documents/UploadVersion/UploadDocumentVersionCommand.cs
- Khi upload file mới cho document đã tồn tại → tạo DocumentVersion mới, tăng Version number trên Document

#### Business Rules (trong Command Handlers)
- **Chỉ creator mới được xóa/restore** → check `document.CreatedBy == currentUser.UserId`
- **Versioning tự động** → khi upload cùng document ID → tạo version record, lưu file cũ vào DocumentVersions

### Api Layer

#### [MODIFY] Features/Documents/DocumentEndpoints.cs
```
PUT    /api/documents/{id}/upload   (Upload new version)
GET    /api/documents/{id}/versions (List versions)
```

---

## Phase 4: Production Ready

### Api Layer

#### [NEW] Health/DatabaseHealthCheck.cs
- Check database connectivity

### Tests

#### [NEW] SimpleDMS.Application.Tests/
- xUnit tests cho các Command/Query handlers
- Mock `IApplicationDbContext`, `IFileStorageService`, `IPasswordHasher`
- Test cases: Upload, Delete (authorized vs unauthorized), Versioning logic

### Docker (Tùy chọn)

#### [NEW] Dockerfile
#### [NEW] docker-compose.yml
- SQL Server container + Api container

---

## Verification Plan

### Automated Tests
```bash
# Build toàn bộ solution
dotnet build SimpleDMS.sln

# Run migrations
dotnet ef database update --project src/SimpleDMS.Infrastructure --startup-project src/SimpleDMS.Api

# Run tests
dotnet test tests/SimpleDMS.Application.Tests

# Run application
dotnet run --project src/SimpleDMS.Api
```

### Manual Verification
- Test qua Swagger UI tại `https://localhost:5001/swagger`
- Upload file → verify file được lưu trong `wwwroot/uploads`
- Soft delete → verify document bị ẩn khỏi GET list
- Restore → verify document xuất hiện lại
- Version upload → verify version history

---

## Thứ tự triển khai

```mermaid
graph TD
    A["1. Solution Setup<br/>sln + 4 projects"] --> B["2. Domain Layer<br/>Entities, Enums, BaseEntity"]
    B --> C["3. Application Layer<br/>Interfaces, Behaviors, Exceptions"]
    C --> D["4. Infrastructure Layer<br/>DbContext, EF Configs, Security"]
    D --> E["5. Api Layer<br/>Program.cs, Middleware, Swagger"]
    E --> F["6. Auth Features<br/>Register, Login"]
    F --> G["7. Document CRUD<br/>Upload, List, Detail, Download, Delete, Restore"]
    G --> H["8. Versioning<br/>Upload Version, List Versions"]
    H --> I["9. Unit Tests"]
    I --> J["10. Docker (optional)"]
```
