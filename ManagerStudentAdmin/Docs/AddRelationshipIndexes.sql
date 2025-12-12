-- Script to add relationship indexes for Course, Class, Semester relationships
-- This script adds unique composite indexes to ensure data integrity

USE [ManagerStudentDB];
GO

-- =============================================
-- Add Unique Composite Index for CourseClass
-- =============================================
-- Ensures one course is taught only once to a class in a semester
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_CourseClasses_CourseId_ClassId_SemesterId' AND object_id = OBJECT_ID('CourseClasses'))
BEGIN
    PRINT 'Creating unique index IX_CourseClasses_CourseId_ClassId_SemesterId...';
    CREATE UNIQUE INDEX IX_CourseClasses_CourseId_ClassId_SemesterId
    ON CourseClasses (CourseId, ClassId, SemesterId);
    PRINT 'Index created successfully.';
END
ELSE
BEGIN
    PRINT 'Index IX_CourseClasses_CourseId_ClassId_SemesterId already exists.';
END
GO

-- =============================================
-- Add Unique Composite Index for Grade
-- =============================================
-- Ensures one student has only one grade record per CourseClass
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Grades_StudentId_CourseClassId' AND object_id = OBJECT_ID('Grades'))
BEGIN
    PRINT 'Creating unique index IX_Grades_StudentId_CourseClassId...';
    CREATE UNIQUE INDEX IX_Grades_StudentId_CourseClassId
    ON Grades (StudentId, CourseClassId);
    PRINT 'Index created successfully.';
END
ELSE
BEGIN
    PRINT 'Index IX_Grades_StudentId_CourseClassId already exists.';
END
GO

-- =============================================
-- Verify Foreign Key Relationships
-- =============================================
PRINT '';
PRINT '==============================================';
PRINT 'Verifying Foreign Key Relationships...';
PRINT '==============================================';

-- CourseClass relationships
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_CourseClasses_Courses_CourseId')
    PRINT '✓ FK_CourseClasses_Courses_CourseId exists';
ELSE
    PRINT '✗ FK_CourseClasses_Courses_CourseId missing';

IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_CourseClasses_Classes_ClassId')
    PRINT '✓ FK_CourseClasses_Classes_ClassId exists';
ELSE
    PRINT '✗ FK_CourseClasses_Classes_ClassId missing';

IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_CourseClasses_Semesters_SemesterId')
    PRINT '✓ FK_CourseClasses_Semesters_SemesterId exists';
ELSE
    PRINT '✗ FK_CourseClasses_Semesters_SemesterId missing';

IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_CourseClasses_Teachers_TeacherId')
    PRINT '✓ FK_CourseClasses_Teachers_TeacherId exists';
ELSE
    PRINT '✗ FK_CourseClasses_Teachers_TeacherId missing';

-- Grade relationships
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Grades_CourseClasses_CourseClassId')
    PRINT '✓ FK_Grades_CourseClasses_CourseClassId exists';
ELSE
    PRINT '✗ FK_Grades_CourseClasses_CourseClassId missing';

IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Grades_Students_StudentId')
    PRINT '✓ FK_Grades_Students_StudentId exists';
ELSE
    PRINT '✗ FK_Grades_Students_StudentId missing';

-- Attendance relationships
IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Attendances_CourseClasses_CourseClassId')
    PRINT '✓ FK_Attendances_CourseClasses_CourseClassId exists';
ELSE
    PRINT '✗ FK_Attendances_CourseClasses_CourseClassId missing';

IF EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Attendances_Students_StudentId')
    PRINT '✓ FK_Attendances_Students_StudentId exists';
ELSE
    PRINT '✗ FK_Attendances_Students_StudentId missing';

PRINT '';
PRINT '==============================================';
PRINT 'Verification Complete!';
PRINT '==============================================';
GO

-- =============================================
-- Display Index Information
-- =============================================
PRINT '';
PRINT '==============================================';
PRINT 'Index Information:';
PRINT '==============================================';

SELECT 
    OBJECT_NAME(i.object_id) AS TableName,
    i.name AS IndexName,
    i.type_desc AS IndexType,
    i.is_unique AS IsUnique,
    STRING_AGG(c.name, ', ') AS Columns
FROM sys.indexes i
INNER JOIN sys.index_columns ic ON i.object_id = ic.object_id AND i.index_id = ic.index_id
INNER JOIN sys.columns c ON ic.object_id = c.object_id AND ic.column_id = c.column_id
WHERE OBJECT_NAME(i.object_id) IN ('CourseClasses', 'Grades', 'Attendances')
    AND i.name IS NOT NULL
GROUP BY OBJECT_NAME(i.object_id), i.name, i.type_desc, i.is_unique
ORDER BY TableName, IndexName;
GO

PRINT '';
PRINT 'Script execution completed successfully!';
GO

