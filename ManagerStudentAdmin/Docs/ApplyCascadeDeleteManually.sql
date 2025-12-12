-- =============================================
-- Script: Áp dụng CASCADE DELETE thủ công
-- Mục đích: Cập nhật các Foreign Key constraints để hỗ trợ CASCADE DELETE
-- Ngày: 02/12/2024
-- =============================================

USE [ManagerStudentDB];
GO

PRINT '==============================================';
PRINT 'BẮT ĐẦU CẬP NHẬT CASCADE DELETE RELATIONSHIPS';
PRINT '==============================================';
PRINT '';

-- =============================================
-- BƯỚC 1: Đánh dấu migration đầu tiên đã được áp dụng
-- =============================================
IF NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = '20251202054223_EnhanceCourseClassRelationships')
BEGIN
    PRINT 'Đánh dấu migration EnhanceCourseClassRelationships đã được áp dụng...';
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES ('20251202054223_EnhanceCourseClassRelationships', '9.0.0');
    PRINT '✓ Đã đánh dấu migration đầu tiên';
END
ELSE
BEGIN
    PRINT '✓ Migration đầu tiên đã được đánh dấu trước đó';
END
GO

PRINT '';
PRINT '==============================================';
PRINT 'BƯỚC 2: CẬP NHẬT FOREIGN KEY CONSTRAINTS';
PRINT '==============================================';
PRINT '';

-- =============================================
-- 2.1. CourseClass - Course (CASCADE)
-- =============================================
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_CourseClasses_Courses_CourseId')
BEGIN
    PRINT 'Cập nhật FK_CourseClasses_Courses_CourseId...';
    ALTER TABLE [CourseClasses] DROP CONSTRAINT [FK_CourseClasses_Courses_CourseId];
    ALTER TABLE [CourseClasses] ADD CONSTRAINT [FK_CourseClasses_Courses_CourseId]
        FOREIGN KEY ([CourseId]) REFERENCES [Courses]([CourseId])
        ON DELETE CASCADE;
    PRINT '✓ Course → CourseClass: CASCADE';
END
GO

-- =============================================
-- 2.2. CourseClass - Class (CASCADE)
-- =============================================
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_CourseClasses_Classes_ClassId')
BEGIN
    PRINT 'Cập nhật FK_CourseClasses_Classes_ClassId...';
    ALTER TABLE [CourseClasses] DROP CONSTRAINT [FK_CourseClasses_Classes_ClassId];
    ALTER TABLE [CourseClasses] ADD CONSTRAINT [FK_CourseClasses_Classes_ClassId]
        FOREIGN KEY ([ClassId]) REFERENCES [Classes]([ClassId])
        ON DELETE CASCADE;
    PRINT '✓ Class → CourseClass: CASCADE';
END
GO

-- =============================================
-- 2.3. CourseClass - Semester (CASCADE)
-- =============================================
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_CourseClasses_Semesters_SemesterId')
BEGIN
    PRINT 'Cập nhật FK_CourseClasses_Semesters_SemesterId...';
    ALTER TABLE [CourseClasses] DROP CONSTRAINT [FK_CourseClasses_Semesters_SemesterId];
    ALTER TABLE [CourseClasses] ADD CONSTRAINT [FK_CourseClasses_Semesters_SemesterId]
        FOREIGN KEY ([SemesterId]) REFERENCES [Semesters]([SemesterId])
        ON DELETE CASCADE;
    PRINT '✓ Semester → CourseClass: CASCADE';
END
GO

-- =============================================
-- 2.4. CourseClass - Teacher (SET NULL)
-- =============================================
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_CourseClasses_Teachers_TeacherId')
BEGIN
    PRINT 'Cập nhật FK_CourseClasses_Teachers_TeacherId...';
    ALTER TABLE [CourseClasses] DROP CONSTRAINT [FK_CourseClasses_Teachers_TeacherId];
    ALTER TABLE [CourseClasses] ADD CONSTRAINT [FK_CourseClasses_Teachers_TeacherId]
        FOREIGN KEY ([TeacherId]) REFERENCES [Teachers]([TeacherId])
        ON DELETE SET NULL;
    PRINT '✓ Teacher → CourseClass: SET NULL';
END
GO

-- =============================================
-- 2.5. Grade - Student (CASCADE)
-- =============================================
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Grades_Students_StudentId')
BEGIN
    PRINT 'Cập nhật FK_Grades_Students_StudentId...';
    ALTER TABLE [Grades] DROP CONSTRAINT [FK_Grades_Students_StudentId];
    ALTER TABLE [Grades] ADD CONSTRAINT [FK_Grades_Students_StudentId]
        FOREIGN KEY ([StudentId]) REFERENCES [Students]([StudentId])
        ON DELETE CASCADE;
    PRINT '✓ Student → Grade: CASCADE';
END
GO

-- =============================================
-- 2.6. Attendance - Student (CASCADE)
-- =============================================
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Attendances_Students_StudentId')
BEGIN
    PRINT 'Cập nhật FK_Attendances_Students_StudentId...';
    ALTER TABLE [Attendances] DROP CONSTRAINT [FK_Attendances_Students_StudentId];
    ALTER TABLE [Attendances] ADD CONSTRAINT [FK_Attendances_Students_StudentId]
        FOREIGN KEY ([StudentId]) REFERENCES [Students]([StudentId])
        ON DELETE CASCADE;
    PRINT '✓ Student → Attendance: CASCADE';
END
GO

-- =============================================
-- 2.7. CourseRegistration - Student (CASCADE)
-- =============================================
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_CourseRegistrations_Students_StudentId')
BEGIN
    PRINT 'Cập nhật FK_CourseRegistrations_Students_StudentId...';
    ALTER TABLE [CourseRegistrations] DROP CONSTRAINT [FK_CourseRegistrations_Students_StudentId];
    ALTER TABLE [CourseRegistrations] ADD CONSTRAINT [FK_CourseRegistrations_Students_StudentId]
        FOREIGN KEY ([StudentId]) REFERENCES [Students]([StudentId])
        ON DELETE CASCADE;
    PRINT '✓ Student → CourseRegistration: CASCADE';
END
GO

-- =============================================
-- 2.8. CourseRegistration - CourseClass (CASCADE)
-- =============================================
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_CourseRegistrations_CourseClasses_CourseClassId')
BEGIN
    PRINT 'Cập nhật FK_CourseRegistrations_CourseClasses_CourseClassId...';
    ALTER TABLE [CourseRegistrations] DROP CONSTRAINT [FK_CourseRegistrations_CourseClasses_CourseClassId];
    ALTER TABLE [CourseRegistrations] ADD CONSTRAINT [FK_CourseRegistrations_CourseClasses_CourseClassId]
        FOREIGN KEY ([CourseClassId]) REFERENCES [CourseClasses]([CourseClassId])
        ON DELETE CASCADE;
    PRINT '✓ CourseClass → CourseRegistration: CASCADE';
END
GO

-- =============================================
-- 2.9. StudentTestSubmission - Student (CASCADE)
-- =============================================
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_StudentTestSubmissions_Students_StudentId')
BEGIN
    PRINT 'Cập nhật FK_StudentTestSubmissions_Students_StudentId...';
    ALTER TABLE [StudentTestSubmissions] DROP CONSTRAINT [FK_StudentTestSubmissions_Students_StudentId];
    ALTER TABLE [StudentTestSubmissions] ADD CONSTRAINT [FK_StudentTestSubmissions_Students_StudentId]
        FOREIGN KEY ([StudentId]) REFERENCES [Students]([StudentId])
        ON DELETE CASCADE;
    PRINT '✓ Student → StudentTestSubmission: CASCADE';
END
GO

-- =============================================
-- BƯỚC 3: Đánh dấu migration thứ hai đã được áp dụng
-- =============================================
IF NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = '20251202055033_UpdateCascadeDeleteRelationships')
BEGIN
    PRINT '';
    PRINT 'Đánh dấu migration UpdateCascadeDeleteRelationships đã được áp dụng...';
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES ('20251202055033_UpdateCascadeDeleteRelationships', '9.0.0');
    PRINT '✓ Đã đánh dấu migration thứ hai';
END
ELSE
BEGIN
    PRINT '';
    PRINT '✓ Migration thứ hai đã được đánh dấu trước đó';
END
GO

-- =============================================
-- BƯỚC 4: KIỂM TRA KẾT QUẢ
-- =============================================
PRINT '';
PRINT '==============================================';
PRINT 'KIỂM TRA KẾT QUẢ';
PRINT '==============================================';
PRINT '';

-- Liệt kê tất cả CASCADE DELETE constraints
PRINT 'Danh sách CASCADE DELETE constraints:';
PRINT '----------------------------------------------';
SELECT 
    fk.name AS [Constraint Name],
    OBJECT_NAME(fk.parent_object_id) AS [Table],
    COL_NAME(fkc.parent_object_id, fkc.parent_column_id) AS [Column],
    OBJECT_NAME(fk.referenced_object_id) AS [Referenced Table],
    fk.delete_referential_action_desc AS [Delete Action]
FROM sys.foreign_keys fk
INNER JOIN sys.foreign_key_columns fkc 
    ON fk.object_id = fkc.constraint_object_id
WHERE fk.delete_referential_action_desc IN ('CASCADE', 'SET_NULL')
ORDER BY 
    OBJECT_NAME(fk.parent_object_id),
    fk.name;

PRINT '';
PRINT '==============================================';
PRINT 'HOÀN TẤT!';
PRINT '==============================================';
PRINT '';
PRINT 'Tất cả CASCADE DELETE relationships đã được cập nhật thành công.';
PRINT 'Hệ thống giờ đây sẽ tự động xóa dữ liệu liên quan theo thứ tự phân cấp.';
PRINT '';
PRINT '⚠️  LƯU Ý: Hãy cẩn thận khi xóa dữ liệu!';
PRINT '';
GO

