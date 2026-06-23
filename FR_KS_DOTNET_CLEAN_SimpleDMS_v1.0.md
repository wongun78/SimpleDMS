# **.NET CLEAN ARCHITECTURE PRACTICE**

**Training Assignments**

**CODE:** FR.KS.DOTNET.CLEAN.PRACTICE.L002

**TYPE:** PRACTICE PROJECT

**DURATION:** 10 - 14 DAYS (80 - 100 HOURS)

## **SimpleDMS - Document Management System**

### **Objectives:**

* Làm quen và nắm vững **Clean Architecture** (Onion Architecture) trong .NET 8.
* Thực hành đầy đủ 4 layers: Domain, Application, Infrastructure, Api.
* Sử dụng **CQRS + MediatR** để xử lý business logic.
* Xây dựng tính năng quản lý tài liệu (Document) với upload, versioning, soft delete.
* Học cách tách biệt rõ ràng giữa Domain logic và Infrastructure (Database, Storage).
* Chuẩn bị nền tảng Clean Architecture vững chắc trước khi vào AvePoint.

### **Prerequisites:**

* .NET 8 SDK
* SQL Server (hoặc PostgreSQL)
* Visual Studio 2022 / Rider / VS Code
* Postman hoặc Swagger
* Kiến thức cơ bản về Clean Architecture

**Lưu ý:** Dự án này **không bắt buộc dùng Azure**. Bạn có thể lưu file vào thư mục local trước, sau này mới chuyển sang Azure Blob Storage.

---

### **Database Schema & Main Entities**

Mọi entity kế thừa từ **BaseEntity** (soft-delete + audit fields).

1. **Users**
   * `Id` (UUID)
   * `Email`, `PasswordHash`, `FullName`
   * `Role` (Enum: Admin, User)

2. **Documents**
   * `Id` (UUID)
   * `Title`, `Description`
   * `FileName`, `FileSize`, `ContentType`
   * `FilePath` hoặc `BlobUri` (lưu đường dẫn file)
   * `Version` (int)
   * `IsDeleted`, `DeletedAt`
   * `CreatedBy`, `CreatedAt`

3. **DocumentVersions** (Versioning)
   * `Id` (UUID)
   * `DocumentId`
   * `VersionNumber`
   * `FileName`, `FileSize`, `FilePath`
   * `CreatedAt`

**BaseEntity** bao gồm:
- `CreatedAt`, `UpdatedAt`, `CreatedBy`, `UpdatedBy`
- `IsDeleted` + Global Query Filter

---

### **Project Requirements & Schedule**

### **Phase 1: Project Setup & Clean Architecture Foundation (2-3 ngày)**

* Khởi tạo solution theo **Clean Architecture** 4 layers:
  * `SimpleDMS.Domain`
  * `SimpleDMS.Application`
  * `SimpleDMS.Infrastructure`
  * `SimpleDMS.Api`
* Thiết kế Entities, Value Objects, Domain Exceptions.
* Cấu hình EF Core, DbContext, Migrations.
* Implement Repository Pattern (nếu cần) và Unit of Work.

### **Phase 2: Authentication & Basic Document CRUD (3-4 ngày)**

* Đăng ký / Đăng nhập (JWT Authentication).
* **API Endpoints:**
  * `POST /api/documents` (Upload file)
  * `GET /api/documents` (List documents + search + pagination)
  * `GET /api/documents/{id}` (Get detail)
  * `GET /api/documents/{id}/download` (Tải file)
  * `DELETE /api/documents/{id}` (Soft Delete)
  * `POST /api/documents/{id}/restore`

* Implement MediatR Commands/Queries trong Application Layer.

### **Phase 3: Versioning & Business Logic (3-4 ngày)**

* Versioning: Khi upload file cùng tên → tự động tạo version mới.
* Business Rule: Chỉ người tạo mới được xóa/restore tài liệu.
* Global Exception Handling + ApiResponse chuẩn.
* FluentValidation cho tất cả Command.
* Logging và Audit cơ bản.

### **Phase 4: Production Ready (1-2 ngày)**

* Swagger/OpenAPI với JWT Authorization.
* Global Exception Middleware.
* Health Checks.
* Docker + docker-compose (tùy chọn).
* Unit Test cơ bản cho Application Layer (xUnit).

**Optional (nâng cao sau này):**
- Azure Blob Storage thay vì lưu local.
- Kết nối Angular frontend.
- Background job cho cleanup file cũ.

---

### **Best Practices & Kiến trúc yêu cầu**

* Tuân thủ nghiêm ngặt **Dependency Rule** của Clean Architecture.
* Domain Layer **không được** phụ thuộc vào EF Core, Azure, hay bất kỳ infrastructure nào.
* Application Layer chứa toàn bộ business logic.
* Infrastructure Layer implement các interface từ Application.
* Sử dụng MediatR + CQRS.
* FluentValidation + Pipeline Behaviors.

---

**Bạn muốn tôi bổ sung thêm gì vào file này không?**

Ví dụ:
- Thêm cấu trúc folder chi tiết
- Thêm Mark Scale & Audit Notes (giống file trước)
- Thêm lộ trình theo ngày cụ thể
- Thêm danh sách Command/Query cần implement

Cứ reply bạn muốn chỉnh gì, mình sẽ cập nhật ngay cho phù hợp.

Bạn muốn bắt đầu triển khai code theo file MD này luôn không? Mình có thể hỗ trợ từng bước từ Domain Layer.