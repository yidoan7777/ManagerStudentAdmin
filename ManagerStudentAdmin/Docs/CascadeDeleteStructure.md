# Cấu Trúc CASCADE DELETE - Hệ Thống Quản Lý Sinh Viên

## 📋 Tổng Quan

Tài liệu này mô tả cấu trúc **CASCADE DELETE** được thiết lập trong hệ thống, cho phép xóa dữ liệu theo thứ tự phân cấp một cách tự động và an toàn.

## 🔗 Cấu Trúc Phân Cấp

```
CẤP 1 (GỐC)
├── Course (Môn học)
├── Class (Lớp học)
├── Semester (Học kỳ)
└── Teacher (Giảng viên)
    │
    ↓ CASCADE DELETE
    │
CẤP 2 (KẾT HỢP)
└── CourseClass (Lớp môn học = Course + Class + Semester + Teacher)
    │
    ↓ CASCADE DELETE
    │
CẤP 3 (DỮ LIỆU LIÊN QUAN)
├── Grade (Điểm)
├── Attendance (Điểm danh)
├── CourseMaterial (Tài liệu)
├── OnlineTest (Bài kiểm tra)
└── CourseRegistration (Đăng ký môn học)
    │
    ↓ CASCADE DELETE
    │
CẤP 4 (CHI TIẾT BÀI KIỂM TRA)
├── TestQuestion (Câu hỏi)
└── StudentTestSubmission (Bài làm của sinh viên)
    │
    ↓ CASCADE DELETE
    │
CẤP 5 (CÂU TRẢ LỜI)
└── StudentAnswer (Câu trả lời của sinh viên)
```

## 🎯 Các Mối Quan Hệ CASCADE DELETE

### 1. CourseClass (Cấp 2) - Nhận CASCADE từ Cấp 1

#### ✅ Course → CourseClass (CASCADE)
```csharp
// Xóa Course → Tự động xóa tất cả CourseClass liên quan
builder.Entity<CourseClass>()
    .HasOne(cc => cc.Course)
    .WithMany(c => c.CourseClasses)
    .HasForeignKey(cc => cc.CourseId)
    .OnDelete(DeleteBehavior.Cascade);
```

**Ví dụ:**
- Xóa môn "Lập trình C#" → Tự động xóa tất cả lớp môn học dạy "Lập trình C#"

#### ✅ Class → CourseClass (CASCADE)
```csharp
// Xóa Class → Tự động xóa tất cả CourseClass liên quan
builder.Entity<CourseClass>()
    .HasOne(cc => cc.Class)
    .WithMany(c => c.CourseClasses)
    .HasForeignKey(cc => cc.ClassId)
    .OnDelete(DeleteBehavior.Cascade);
```

**Ví dụ:**
- Xóa lớp "CNTT K17" → Tự động xóa tất cả môn học mà lớp này đã đăng ký

#### ✅ Semester → CourseClass (CASCADE)
```csharp
// Xóa Semester → Tự động xóa tất cả CourseClass liên quan
builder.Entity<CourseClass>()
    .HasOne(cc => cc.Semester)
    .WithMany(s => s.CourseClasses)
    .HasForeignKey(cc => cc.SemesterId)
    .OnDelete(DeleteBehavior.Cascade);
```

**Ví dụ:**
- Xóa học kỳ "HK1 2024-2025" → Tự động xóa tất cả môn học trong học kỳ đó

#### ⚠️ Teacher → CourseClass (SET NULL)
```csharp
// Xóa Teacher → SetNull (không xóa CourseClass, chỉ set TeacherId = null)
builder.Entity<CourseClass>()
    .HasOne(cc => cc.Teacher)
    .WithMany(t => t.CourseClasses)
    .HasForeignKey(cc => cc.TeacherId)
    .OnDelete(DeleteBehavior.SetNull);
```

**Lý do:** Khi giảng viên nghỉ việc, không nên xóa toàn bộ lớp môn học, chỉ cần set TeacherId = null và có thể gán giảng viên mới.

---

### 2. Dữ Liệu Liên Quan (Cấp 3) - Nhận CASCADE từ CourseClass

#### ✅ CourseClass → Grade (CASCADE)
```csharp
// Xóa CourseClass → Tự động xóa tất cả Grade liên quan
builder.Entity<Grade>()
    .HasOne(g => g.CourseClass)
    .WithMany(cc => cc.Grades)
    .HasForeignKey(g => g.CourseClassId)
    .OnDelete(DeleteBehavior.Cascade);
```

**Ví dụ:**
- Xóa lớp môn học "Lập trình C# - CNTT K17 - HK1" → Tự động xóa tất cả điểm của sinh viên trong lớp đó

#### ✅ Student → Grade (CASCADE)
```csharp
// Xóa Student → Tự động xóa tất cả Grade của sinh viên đó
builder.Entity<Grade>()
    .HasOne(g => g.Student)
    .WithMany(s => s.Grades)
    .HasForeignKey(g => g.StudentId)
    .OnDelete(DeleteBehavior.Cascade);
```

**Ví dụ:**
- Xóa sinh viên → Tự động xóa tất cả điểm của sinh viên đó

#### ✅ CourseClass → Attendance (CASCADE)
```csharp
// Xóa CourseClass → Tự động xóa tất cả Attendance liên quan
builder.Entity<Attendance>()
    .HasOne(a => a.CourseClass)
    .WithMany(cc => cc.Attendances)
    .HasForeignKey(a => a.CourseClassId)
    .OnDelete(DeleteBehavior.Cascade);
```

#### ✅ Student → Attendance (CASCADE)
```csharp
// Xóa Student → Tự động xóa tất cả Attendance của sinh viên đó
builder.Entity<Attendance>()
    .HasOne(a => a.Student)
    .WithMany(s => s.Attendances)
    .HasForeignKey(a => a.StudentId)
    .OnDelete(DeleteBehavior.Cascade);
```

#### ✅ CourseClass → CourseMaterial (CASCADE)
```csharp
// Xóa CourseClass → Tự động xóa tất cả tài liệu liên quan
builder.Entity<CourseMaterial>()
    .HasOne(cm => cm.CourseClass)
    .WithMany(cc => cc.CourseMaterials)
    .HasForeignKey(cm => cm.CourseClassId)
    .OnDelete(DeleteBehavior.Cascade);
```

#### ✅ CourseClass → OnlineTest (CASCADE)
```csharp
// Xóa CourseClass → Tự động xóa tất cả bài kiểm tra liên quan
builder.Entity<OnlineTest>()
    .HasOne(ot => ot.CourseClass)
    .WithMany(cc => cc.OnlineTests)
    .HasForeignKey(ot => ot.CourseClassId)
    .OnDelete(DeleteBehavior.Cascade);
```

#### ✅ CourseClass → CourseRegistration (CASCADE)
```csharp
// Xóa CourseClass → Tự động xóa tất cả đăng ký môn học liên quan
builder.Entity<CourseRegistration>()
    .HasOne(cr => cr.CourseClass)
    .WithMany(cc => cc.CourseRegistrations)
    .HasForeignKey(cr => cr.CourseClassId)
    .OnDelete(DeleteBehavior.Cascade);
```

#### ✅ Student → CourseRegistration (CASCADE)
```csharp
// Xóa Student → Tự động xóa tất cả đăng ký môn học của sinh viên đó
builder.Entity<CourseRegistration>()
    .HasOne(cr => cr.Student)
    .WithMany()
    .HasForeignKey(cr => cr.StudentId)
    .OnDelete(DeleteBehavior.Cascade);
```

---

### 3. Chi Tiết Bài Kiểm Tra (Cấp 4) - Nhận CASCADE từ OnlineTest

#### ✅ OnlineTest → TestQuestion (CASCADE)
```csharp
// Xóa OnlineTest → Tự động xóa tất cả câu hỏi
builder.Entity<TestQuestion>()
    .HasOne(tq => tq.Test)
    .WithMany(ot => ot.Questions)
    .HasForeignKey(tq => tq.TestId)
    .OnDelete(DeleteBehavior.Cascade);
```

#### ✅ OnlineTest → StudentTestSubmission (CASCADE)
```csharp
// Xóa OnlineTest → Tự động xóa tất cả bài làm của sinh viên
builder.Entity<StudentTestSubmission>()
    .HasOne(sts => sts.Test)
    .WithMany(ot => ot.Submissions)
    .HasForeignKey(sts => sts.TestId)
    .OnDelete(DeleteBehavior.Cascade);
```

#### ✅ Student → StudentTestSubmission (CASCADE)
```csharp
// Xóa Student → Tự động xóa tất cả bài làm của sinh viên đó
builder.Entity<StudentTestSubmission>()
    .HasOne(sts => sts.Student)
    .WithMany()
    .HasForeignKey(sts => sts.StudentId)
    .OnDelete(DeleteBehavior.Cascade);
```

---

### 4. Câu Trả Lời (Cấp 5) - Nhận CASCADE từ StudentTestSubmission

#### ✅ StudentTestSubmission → StudentAnswer (CASCADE)
```csharp
// Xóa StudentTestSubmission → Tự động xóa tất cả câu trả lời
builder.Entity<StudentAnswer>()
    .HasOne(sa => sa.Submission)
    .WithMany(sts => sts.Answers)
    .HasForeignKey(sa => sa.SubmissionId)
    .OnDelete(DeleteBehavior.Cascade);
```

---

## 📊 Ví Dụ Thực Tế

### Ví dụ 1: Xóa Môn Học (Course)

**Hành động:** Xóa môn "Lập trình C#"

**Cascade tự động:**
1. ✅ Xóa tất cả `CourseClass` dạy môn "Lập trình C#"
2. ✅ Xóa tất cả `Grade` của các lớp môn học đó
3. ✅ Xóa tất cả `Attendance` của các lớp môn học đó
4. ✅ Xóa tất cả `CourseMaterial` của các lớp môn học đó
5. ✅ Xóa tất cả `OnlineTest` của các lớp môn học đó
6. ✅ Xóa tất cả `TestQuestion` của các bài kiểm tra đó
7. ✅ Xóa tất cả `StudentTestSubmission` của các bài kiểm tra đó
8. ✅ Xóa tất cả `StudentAnswer` của các bài làm đó
9. ✅ Xóa tất cả `CourseRegistration` liên quan

### Ví dụ 2: Xóa Lớp Học (Class)

**Hành động:** Xóa lớp "CNTT K17"

**Cascade tự động:**
1. ✅ Xóa tất cả `CourseClass` của lớp "CNTT K17"
2. ✅ Xóa tất cả dữ liệu liên quan (Grade, Attendance, Materials, Tests, Registrations...)
3. ⚠️ **Lưu ý:** Sinh viên trong lớp sẽ có `ClassId = null` (vì Student → Class là SetNull)

### Ví dụ 3: Xóa Học Kỳ (Semester)

**Hành động:** Xóa học kỳ "HK1 2024-2025"

**Cascade tự động:**
1. ✅ Xóa tất cả `CourseClass` trong học kỳ đó
2. ✅ Xóa tất cả dữ liệu liên quan của các lớp môn học trong học kỳ

### Ví dụ 4: Xóa Sinh Viên (Student)

**Hành động:** Xóa sinh viên "Nguyễn Văn A"

**Cascade tự động:**
1. ✅ Xóa tất cả `Grade` của sinh viên
2. ✅ Xóa tất cả `Attendance` của sinh viên
3. ✅ Xóa tất cả `CourseRegistration` của sinh viên
4. ✅ Xóa tất cả `StudentTestSubmission` của sinh viên
5. ✅ Xóa tất cả `StudentAnswer` của sinh viên

### Ví dụ 5: Xóa Giảng Viên (Teacher)

**Hành động:** Xóa giảng viên "Trần Thị B"

**Cascade tự động:**
1. ⚠️ **SetNull:** Tất cả `CourseClass` do giảng viên này dạy sẽ có `TeacherId = null`
2. ⚠️ **SetNull:** Tất cả `Class` do giảng viên này làm chủ nhiệm sẽ có `TeacherId = null`
3. ❌ **Không xóa:** CourseClass, Grade, Attendance vẫn được giữ lại

---

## 🔒 Các Mối Quan Hệ KHÔNG CASCADE (SetNull/Restrict)

### SetNull - Giữ lại dữ liệu, chỉ set NULL

1. **Teacher → CourseClass**: Xóa giảng viên → `TeacherId = null` trong CourseClass
2. **Teacher → Class**: Xóa giảng viên chủ nhiệm → `TeacherId = null` trong Class
3. **Class → Student**: Xóa lớp → `ClassId = null` trong Student
4. **ApplicationUser → CourseMaterial**: Xóa người upload → `UploadedBy = null`
5. **ApplicationUser → OnlineTest**: Xóa người tạo → `CreatedBy = null`
6. **ApplicationUser → CourseRegistration**: Xóa người duyệt → `ApprovedBy = null`

### Restrict - Giữ tham chiếu, không cho xóa nếu có liên kết

1. **TestQuestion → StudentAnswer**: Không xóa câu hỏi nếu có câu trả lời

---

## 🛠️ Cách Áp Dụng Migration

### Bước 1: Kiểm tra Migration
```bash
cd ManagerStudentAdmin
dotnet ef migrations list
```

### Bước 2: Áp dụng Migration
```bash
dotnet ef database update
```

### Bước 3: Kiểm tra trong SQL Server
```sql
-- Xem tất cả Foreign Key constraints
SELECT 
    fk.name AS ForeignKeyName,
    OBJECT_NAME(fk.parent_object_id) AS TableName,
    COL_NAME(fkc.parent_object_id, fkc.parent_column_id) AS ColumnName,
    OBJECT_NAME(fk.referenced_object_id) AS ReferencedTable,
    COL_NAME(fkc.referenced_object_id, fkc.referenced_column_id) AS ReferencedColumn,
    fk.delete_referential_action_desc AS DeleteAction
FROM sys.foreign_keys fk
INNER JOIN sys.foreign_key_columns fkc 
    ON fk.object_id = fkc.constraint_object_id
WHERE fk.delete_referential_action_desc = 'CASCADE'
ORDER BY TableName, ForeignKeyName;
```

---

## ⚠️ Lưu Ý Quan Trọng

### 1. Sao Lưu Dữ Liệu
Trước khi áp dụng migration, **PHẢI** backup database:
```sql
BACKUP DATABASE ManagerStudentDB 
TO DISK = 'C:\Backup\ManagerStudentDB_BeforeCascade.bak'
WITH FORMAT, INIT, NAME = 'Full Backup Before Cascade Delete';
```

### 2. Test Trên Môi Trường Development
- Không áp dụng trực tiếp trên Production
- Test kỹ trên Development/Staging trước

### 3. Hiểu Rõ Hậu Quả
- Xóa 1 Course có thể xóa hàng ngàn bản ghi liên quan
- Xóa 1 Semester có thể xóa toàn bộ dữ liệu học kỳ
- **KHÔNG THỂ HOÀN TÁC** sau khi xóa

### 4. Thêm Xác Nhận Trong Code
Khi xóa dữ liệu quan trọng, thêm xác nhận:
```csharp
[HttpPost]
public async Task<IActionResult> DeleteCourse(int id)
{
    var course = await _context.Courses
        .Include(c => c.CourseClasses)
        .FirstOrDefaultAsync(c => c.CourseId == id);
    
    if (course == null) return NotFound();
    
    // Đếm số lượng dữ liệu sẽ bị xóa
    int affectedClasses = course.CourseClasses.Count;
    
    // Yêu cầu xác nhận từ người dùng
    if (!confirmed)
    {
        return Json(new { 
            requireConfirm = true, 
            message = $"Xóa môn học này sẽ xóa {affectedClasses} lớp môn học và tất cả dữ liệu liên quan. Bạn có chắc chắn?" 
        });
    }
    
    _context.Courses.Remove(course);
    await _context.SaveChangesAsync();
    
    return RedirectToAction(nameof(Index));
}
```

---

## 📝 Tóm Tắt

✅ **Cascade Delete** giúp:
- Tự động xóa dữ liệu liên quan theo thứ tự phân cấp
- Đảm bảo tính toàn vẹn dữ liệu
- Giảm code thủ công

⚠️ **Cần cẩn thận:**
- Hiểu rõ cấu trúc phân cấp
- Backup trước khi áp dụng
- Test kỹ trên môi trường Development
- Thêm xác nhận khi xóa dữ liệu quan trọng

---

**Ngày tạo:** 02/12/2024  
**Phiên bản:** 1.0  
**Migration:** `20251202055033_UpdateCascadeDeleteRelationships`

