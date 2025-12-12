# 🔧 HƯỚNG DẪN ÁP DỤNG CASCADE DELETE

## 📋 Tổng Quan

Tài liệu này hướng dẫn cách áp dụng CASCADE DELETE vào database hiện có của bạn.

## ⚠️ QUAN TRỌNG - ĐỌC TRƯỚC KHI THỰC HIỆN

### 1. Backup Database
**BẮT BUỘC** phải backup database trước khi thực hiện:

```sql
-- Mở SQL Server Management Studio (SSMS)
-- Chạy lệnh sau:

BACKUP DATABASE [ManagerStudentDB] 
TO DISK = 'C:\Backup\ManagerStudentDB_BeforeCascade_20241202.bak'
WITH FORMAT, INIT, 
NAME = 'Full Backup Before Cascade Delete',
DESCRIPTION = 'Backup trước khi áp dụng CASCADE DELETE';
GO
```

### 2. Hiểu Rõ Hậu Quả
Sau khi áp dụng CASCADE DELETE:
- ✅ Xóa **Course** → Tự động xóa tất cả **CourseClass**, **Grade**, **Attendance**, **CourseMaterial**, **OnlineTest** liên quan
- ✅ Xóa **Class** → Tự động xóa tất cả **CourseClass** và dữ liệu liên quan
- ✅ Xóa **Semester** → Tự động xóa tất cả **CourseClass** trong học kỳ đó
- ✅ Xóa **Student** → Tự động xóa tất cả **Grade**, **Attendance**, **CourseRegistration**, **StudentTestSubmission**
- ⚠️ Xóa **Teacher** → Chỉ set `TeacherId = NULL`, không xóa CourseClass

## 🚀 CÁCH 1: Áp Dụng Bằng SQL Script (KHUYẾN NGHỊ)

### Bước 1: Mở SQL Server Management Studio (SSMS)

1. Kết nối đến SQL Server của bạn
2. Chọn database `ManagerStudentDB`

### Bước 2: Chạy Script

1. Mở file: `ManagerStudentAdmin/Docs/ApplyCascadeDeleteManually.sql`
2. Copy toàn bộ nội dung
3. Paste vào SSMS Query Window
4. Nhấn **F5** hoặc **Execute**

### Bước 3: Kiểm Tra Kết Quả

Script sẽ hiển thị:
```
==============================================
BẮT ĐẦU CẬP NHẬT CASCADE DELETE RELATIONSHIPS
==============================================

✓ Đã đánh dấu migration đầu tiên
✓ Course → CourseClass: CASCADE
✓ Class → CourseClass: CASCADE
✓ Semester → CourseClass: CASCADE
✓ Teacher → CourseClass: SET NULL
✓ Student → Grade: CASCADE
✓ Student → Attendance: CASCADE
✓ Student → CourseRegistration: CASCADE
✓ CourseClass → CourseRegistration: CASCADE
✓ Student → StudentTestSubmission: CASCADE
✓ Đã đánh dấu migration thứ hai

==============================================
KIỂM TRA KẾT QUẢ
==============================================

[Danh sách các CASCADE constraints]

==============================================
HOÀN TẤT!
==============================================
```

---

## 🔧 CÁCH 2: Áp Dụng Bằng Entity Framework (Nếu Cách 1 Không Hoạt Động)

### Bước 1: Đánh dấu migration đầu tiên

Mở SSMS và chạy:

```sql
USE [ManagerStudentDB];
GO

-- Kiểm tra bảng __EFMigrationsHistory có tồn tại chưa
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = '__EFMigrationsHistory')
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END
GO

-- Đánh dấu migration đầu tiên đã được áp dụng
IF NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = '20251202054223_EnhanceCourseClassRelationships')
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES ('20251202054223_EnhanceCourseClassRelationships', '9.0.0');
    PRINT 'Đã đánh dấu migration EnhanceCourseClassRelationships';
END
GO
```

### Bước 2: Áp dụng migration thứ hai

Mở PowerShell/Terminal trong thư mục project và chạy:

```powershell
cd "C:\Users\YIDOAN\Desktop\STUDENT MANAGER\ManagerStudentAdmin\ManagerStudentAdmin"
dotnet ef database update --context ApplicationDbContext
```

---

## 🧪 KIỂM TRA SAU KHI ÁP DỤNG

### 1. Kiểm tra CASCADE constraints trong SSMS

```sql
USE [ManagerStudentDB];
GO

-- Xem tất cả CASCADE DELETE constraints
SELECT 
    fk.name AS [Constraint Name],
    OBJECT_NAME(fk.parent_object_id) AS [Table],
    COL_NAME(fkc.parent_object_id, fkc.parent_column_id) AS [Column],
    OBJECT_NAME(fk.referenced_object_id) AS [Referenced Table],
    fk.delete_referential_action_desc AS [Delete Action]
FROM sys.foreign_keys fk
INNER JOIN sys.foreign_key_columns fkc 
    ON fk.object_id = fkc.constraint_object_id
WHERE fk.delete_referential_action_desc = 'CASCADE'
ORDER BY 
    OBJECT_NAME(fk.parent_object_id),
    fk.name;
```

### 2. Test CASCADE DELETE (Trên dữ liệu test)

**⚠️ CẢNH BÁO: Chỉ test trên dữ liệu không quan trọng!**

```sql
-- Tạo dữ liệu test
INSERT INTO Courses (CourseName, CourseCode, Credits, IsActive)
VALUES (N'Test Course', 'TEST001', 3, 1);

DECLARE @TestCourseId INT = SCOPE_IDENTITY();

-- Tạo CourseClass test
INSERT INTO CourseClasses (CourseId, ClassId, SemesterId, TeacherId, IsActive)
SELECT @TestCourseId, 
       (SELECT TOP 1 ClassId FROM Classes), 
       (SELECT TOP 1 SemesterId FROM Semesters),
       (SELECT TOP 1 TeacherId FROM Teachers),
       1;

DECLARE @TestCourseClassId INT = SCOPE_IDENTITY();

-- Kiểm tra dữ liệu đã tạo
SELECT * FROM Courses WHERE CourseId = @TestCourseId;
SELECT * FROM CourseClasses WHERE CourseClassId = @TestCourseClassId;

-- Test CASCADE DELETE
DELETE FROM Courses WHERE CourseId = @TestCourseId;

-- Kiểm tra CourseClass đã bị xóa chưa
SELECT * FROM CourseClasses WHERE CourseClassId = @TestCourseClassId;
-- Kết quả: Không có dữ liệu (đã bị xóa cascade)

PRINT 'CASCADE DELETE hoạt động đúng!';
```

---

## 📊 KIỂM TRA MIGRATIONS

### Xem danh sách migrations đã áp dụng

```powershell
cd "C:\Users\YIDOAN\Desktop\STUDENT MANAGER\ManagerStudentAdmin\ManagerStudentAdmin"
dotnet ef migrations list --context ApplicationDbContext
```

Kết quả mong đợi:
```
20251202054223_EnhanceCourseClassRelationships (Applied)
20251202055033_UpdateCascadeDeleteRelationships (Applied)
```

### Kiểm tra trong database

```sql
SELECT * FROM [__EFMigrationsHistory]
ORDER BY [MigrationId];
```

Kết quả mong đợi:
```
MigrationId                                          ProductVersion
--------------------------------------------------  --------------
20251202054223_EnhanceCourseClassRelationships      9.0.0
20251202055033_UpdateCascadeDeleteRelationships     9.0.0
```

---

## ❌ XỬ LÝ LỖI

### Lỗi: "There is already an object named 'AspNetRoles' in the database"

**Nguyên nhân:** Database đã tồn tại, migration đang cố tạo lại các bảng.

**Giải pháp:** Sử dụng **CÁCH 1** (SQL Script) hoặc đánh dấu migration đầu tiên như **CÁCH 2 - Bước 1**.

### Lỗi: "Could not drop constraint... because one or more objects access this column"

**Nguyên nhân:** Có dữ liệu đang vi phạm ràng buộc.

**Giải pháp:**
1. Kiểm tra dữ liệu:
```sql
-- Tìm dữ liệu orphan (không có parent)
SELECT * FROM CourseClasses WHERE CourseId NOT IN (SELECT CourseId FROM Courses);
SELECT * FROM Grades WHERE StudentId NOT IN (SELECT StudentId FROM Students);
```

2. Xóa hoặc sửa dữ liệu vi phạm trước khi áp dụng migration.

### Lỗi: "Cannot insert the value NULL into column 'TeacherId'"

**Nguyên nhân:** Cột `TeacherId` không cho phép NULL.

**Giải pháp:**
```sql
-- Cho phép TeacherId NULL trong CourseClasses
ALTER TABLE CourseClasses ALTER COLUMN TeacherId INT NULL;
```

---

## 🔄 ROLLBACK (Hoàn Tác)

Nếu muốn hoàn tác CASCADE DELETE:

### Cách 1: Restore từ Backup

```sql
USE master;
GO

-- Ngắt kết nối đến database
ALTER DATABASE [ManagerStudentDB] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
GO

-- Restore
RESTORE DATABASE [ManagerStudentDB] 
FROM DISK = 'C:\Backup\ManagerStudentDB_BeforeCascade_20241202.bak'
WITH REPLACE;
GO

-- Cho phép kết nối lại
ALTER DATABASE [ManagerStudentDB] SET MULTI_USER;
GO
```

### Cách 2: Rollback Migration

```powershell
cd "C:\Users\YIDOAN\Desktop\STUDENT MANAGER\ManagerStudentAdmin\ManagerStudentAdmin"
dotnet ef database update 20251202054223_EnhanceCourseClassRelationships --context ApplicationDbContext
```

---

## 📝 CHECKLIST

Trước khi áp dụng:
- [ ] Đã backup database
- [ ] Đã đọc và hiểu tài liệu `CascadeDeleteStructure.md`
- [ ] Đã test trên môi trường Development/Staging
- [ ] Đã thông báo cho team về thay đổi này

Sau khi áp dụng:
- [ ] Đã kiểm tra CASCADE constraints
- [ ] Đã test CASCADE DELETE với dữ liệu test
- [ ] Đã kiểm tra migrations đã được áp dụng
- [ ] Đã cập nhật code xóa dữ liệu (thêm xác nhận)

---

## 📞 HỖ TRỢ

Nếu gặp vấn đề:
1. Kiểm tra lại các bước trong tài liệu này
2. Xem file log trong SSMS
3. Kiểm tra file `CascadeDeleteStructure.md` để hiểu rõ cấu trúc
4. Restore từ backup nếu cần thiết

---

**Ngày tạo:** 02/12/2024  
**Phiên bản:** 1.0  
**Tác giả:** AI Assistant

