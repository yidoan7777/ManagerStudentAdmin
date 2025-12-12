# Database Relationships Documentation

## Overview
This document explains the relationships between Course (Môn học), Class (Lớp học), Semester (Học kỳ), and related entities in the Student Management System.

---

## Core Entities

### 1. **Course** (Môn học)
Represents a subject/course that can be taught.

**Properties:**
- `CourseId` (PK)
- `CourseName` - Name of the course
- `CourseCode` - Unique code (e.g., "CS101")
- `Credits` - Number of credits (1-10)
- `Description` - Course description
- `IsActive` - Active status

**Relationships:**
- One Course can have many CourseClasses (1:N)

**Example:** "Introduction to Programming", "Database Systems", "Web Development"

---

### 2. **Class** (Lớp học)
Represents a student class/cohort.

**Properties:**
- `ClassId` (PK)
- `ClassName` - Name of the class
- `ClassCode` - Unique code (e.g., "D19_CNTT1")
- `TeacherId` - Homeroom teacher (optional)
- `CourseYear` - Academic year (e.g., 2019, 2020)
- `IsActive` - Active status

**Relationships:**
- One Class can have many Students (1:N)
- One Class can have many CourseClasses (1:N)
- One Class has one Teacher (homeroom) (N:1, optional)

**Example:** "D19_CNTT1", "D20_KT2", "D21_QTKD3"

---

### 3. **Semester** (Học kỳ)
Represents an academic semester/term.

**Properties:**
- `SemesterId` (PK)
- `SemesterName` - Name (e.g., "Semester 1 - 2024-2025")
- `SemesterCode` - Code (e.g., "HK1-2024")
- `Year` - Academic year (e.g., 2024)
- `Term` - Term number (1, 2, 3 for summer)
- `StartDate` - Start date
- `EndDate` - End date
- `IsActive` - Active status

**Relationships:**
- One Semester can have many CourseClasses (1:N)

**Example:** "Semester 1 - 2024-2025", "Semester 2 - 2024-2025"

---

### 4. **CourseClass** (Lớp môn học)
**The central linking entity** that connects Course, Class, Semester, and Teacher.
Represents a specific instance of a course being taught to a class in a semester by a teacher.

**Properties:**
- `CourseClassId` (PK)
- `CourseId` (FK) - Which course
- `ClassId` (FK) - Which class
- `SemesterId` (FK) - Which semester
- `TeacherId` (FK) - Which teacher
- `Schedule` - Schedule (e.g., "Mon, Wed, Fri (7h-9h)")
- `Room` - Classroom (e.g., "A101")
- `StartDate` - Start date
- `EndDate` - End date
- `IsActive` - Active status

**Relationships:**
- Many CourseClasses belong to one Course (N:1)
- Many CourseClasses belong to one Class (N:1)
- Many CourseClasses belong to one Semester (N:1)
- Many CourseClasses belong to one Teacher (N:1)
- One CourseClass has many Grades (1:N)
- One CourseClass has many Attendances (1:N)
- One CourseClass has many CourseMaterials (1:N)
- One CourseClass has many OnlineTests (1:N)
- One CourseClass has many CourseRegistrations (1:N)

**Unique Constraint:**
- (CourseId, ClassId, SemesterId) must be unique
- This ensures one course is taught only once to a class in a semester

**Example:**
- "Introduction to Programming" taught to "D19_CNTT1" in "Semester 1 - 2024-2025" by "Teacher Nguyen Van A"

---

## Supporting Entities

### 5. **Teacher** (Giảng viên)
**Relationships:**
- One Teacher can be homeroom teacher of many Classes (1:N, optional)
- One Teacher can teach many CourseClasses (1:N)

### 6. **Student** (Sinh viên)
**Relationships:**
- Many Students belong to one Class (N:1, optional)
- One Student has many Grades (1:N)
- One Student has many Attendances (1:N)
- One Student has many CourseRegistrations (1:N)

### 7. **Grade** (Điểm số)
Stores grades for a student in a specific CourseClass.

**Properties:**
- `GradeId` (PK)
- `StudentId` (FK)
- `CourseClassId` (FK)
- `AttendanceScore` - Attendance score (0-10)
- `MidtermScore` - Midterm score (0-10)
- `FinalScore` - Final score (0-10)
- `AverageScore` - Average score (0-10)
- `LetterGrade` - Letter grade (A, B+, B, C+, C, D, F)
- `Notes` - Additional notes

**Relationships:**
- Many Grades belong to one Student (N:1)
- Many Grades belong to one CourseClass (N:1)

**Unique Constraint:**
- (StudentId, CourseClassId) must be unique
- This ensures one student has only one grade record per CourseClass

### 8. **Attendance** (Điểm danh)
Tracks student attendance for each CourseClass session.

**Properties:**
- `AttendanceId` (PK)
- `StudentId` (FK)
- `CourseClassId` (FK)
- `AttendanceDate` - Date of attendance
- `Status` - Status (Present, Absent with permission, Absent without permission, Late)
- `Notes` - Additional notes

**Relationships:**
- Many Attendances belong to one Student (N:1)
- Many Attendances belong to one CourseClass (N:1)

### 9. **CourseRegistration** (Đăng ký môn học)
Tracks student course registrations.

**Properties:**
- `CourseRegistrationId` (PK)
- `StudentId` (FK)
- `CourseClassId` (FK)
- `RegistrationDate` - Registration date
- `Status` - Status (Pending, Approved, Rejected)
- `ApprovedBy` (FK) - Approver user ID
- `ApprovedDate` - Approval date

**Relationships:**
- Many CourseRegistrations belong to one Student (N:1)
- Many CourseRegistrations belong to one CourseClass (N:1)
- Many CourseRegistrations approved by one User (N:1, optional)

**Unique Constraint:**
- (StudentId, CourseClassId) must be unique
- This ensures one student can only register once for a CourseClass

---

## E-Learning Entities

### 10. **CourseMaterial** (Tài liệu học tập)
Learning materials for a CourseClass.

**Relationships:**
- Many CourseMaterials belong to one CourseClass (N:1)
- Many CourseMaterials uploaded by one User (N:1)

### 11. **OnlineTest** (Bài kiểm tra trực tuyến)
Online tests for a CourseClass.

**Relationships:**
- Many OnlineTests belong to one CourseClass (N:1)
- Many OnlineTests created by one User (N:1)
- One OnlineTest has many TestQuestions (1:N)
- One OnlineTest has many StudentTestSubmissions (1:N)

---

## Relationship Diagram

```
Course (1) ──────────────┐
                         │
Class (1) ───────────────┤
                         ├──> CourseClass (N) ──┬──> Grade (N)
Semester (1) ────────────┤                       │
                         │                       ├──> Attendance (N)
Teacher (1) ─────────────┘                       │
                                                 ├──> CourseMaterial (N)
                                                 │
Student (1) ─────────────────────────────────────┤──> OnlineTest (N)
                                                 │
                                                 └──> CourseRegistration (N)
```

---

## Business Rules

1. **Course Assignment:**
   - A Course can be taught to multiple Classes in different Semesters
   - A Course can be taught by different Teachers
   - A Course taught to the same Class in the same Semester must be unique

2. **Class Management:**
   - A Class can take multiple Courses in a Semester
   - A Class can have one homeroom Teacher (optional)
   - Students belong to one Class

3. **Semester Management:**
   - Each Semester has a start and end date
   - Multiple CourseClasses can run in the same Semester
   - Only one Semester should be active at a time

4. **Grade Management:**
   - Each Student has one Grade record per CourseClass
   - Grades include: Attendance, Midterm, Final, and Average scores
   - Letter grades are calculated based on Average score

5. **Attendance Tracking:**
   - Attendance is tracked per session for each CourseClass
   - Multiple attendance records per Student per CourseClass (one per session)
   - Status can be: Present, Absent (with/without permission), Late

6. **Course Registration:**
   - Students can register for CourseClasses
   - Each registration must be approved by an authorized user
   - Students cannot register twice for the same CourseClass

---

## Delete Behaviors

- **Cascade:** Deleting a CourseClass deletes all related Grades, Attendances, Materials, Tests
- **Restrict:** Cannot delete Course, Class, Semester, Teacher, or Student if they have related CourseClasses
- **SetNull:** Deleting a Teacher sets Class.TeacherId to null (for homeroom teacher)

---

## Example Scenario

**Scenario:** "Introduction to Programming" course for class "D19_CNTT1" in "Semester 1 - 2024-2025"

1. **Create Course:** "Introduction to Programming" (CS101, 3 credits)
2. **Create Class:** "D19_CNTT1" (Computer Science, Year 2019)
3. **Create Semester:** "Semester 1 - 2024-2025" (Sep 2024 - Jan 2025)
4. **Assign Teacher:** Teacher "Nguyen Van A" to teach this course
5. **Create CourseClass:** Links all above entities
   - Course: CS101
   - Class: D19_CNTT1
   - Semester: HK1-2024
   - Teacher: Nguyen Van A
   - Schedule: Mon, Wed, Fri (7h-9h)
   - Room: A101

6. **Students Register:** Students from D19_CNTT1 register for this CourseClass
7. **Track Attendance:** Record attendance for each session
8. **Upload Materials:** Teacher uploads lecture slides, assignments
9. **Create Tests:** Teacher creates online tests
10. **Record Grades:** Enter midterm and final scores, calculate average

---

## Database Indexes

### Unique Indexes:
- `Student.StudentCode` - Unique
- `Teacher.TeacherCode` - Unique
- `Course.CourseCode` - Unique
- `CourseClass (CourseId, ClassId, SemesterId)` - Composite Unique
- `Grade (StudentId, CourseClassId)` - Composite Unique
- `CourseRegistration (StudentId, CourseClassId)` - Composite Unique

### Foreign Key Indexes:
- All foreign keys automatically have indexes for query performance

---

## Query Examples

### 1. Get all courses taught to a specific class in a semester:
```csharp
var courses = context.CourseClasses
    .Include(cc => cc.Course)
    .Include(cc => cc.Teacher)
    .Where(cc => cc.ClassId == classId && cc.SemesterId == semesterId)
    .ToList();
```

### 2. Get all students' grades for a specific course:
```csharp
var grades = context.Grades
    .Include(g => g.Student)
    .Include(g => g.CourseClass)
        .ThenInclude(cc => cc.Course)
    .Where(g => g.CourseClass.CourseId == courseId)
    .ToList();
```

### 3. Get all courses a teacher is teaching this semester:
```csharp
var teacherCourses = context.CourseClasses
    .Include(cc => cc.Course)
    .Include(cc => cc.Class)
    .Include(cc => cc.Semester)
    .Where(cc => cc.TeacherId == teacherId && cc.Semester.IsActive)
    .ToList();
```

### 4. Get attendance records for a student in a course:
```csharp
var attendance = context.Attendances
    .Include(a => a.CourseClass)
        .ThenInclude(cc => cc.Course)
    .Where(a => a.StudentId == studentId && a.CourseClass.CourseId == courseId)
    .OrderBy(a => a.AttendanceDate)
    .ToList();
```

---

## Conclusion

This relationship structure provides:
- ✅ Flexibility: Courses can be taught to any class in any semester
- ✅ Reusability: Same course can be reused across multiple classes and semesters
- ✅ Tracking: Complete tracking of grades, attendance, materials, and tests
- ✅ Scalability: Easy to add new courses, classes, and semesters
- ✅ Data Integrity: Unique constraints prevent duplicate records
- ✅ Performance: Proper indexes for fast queries

The **CourseClass** entity is the key that ties everything together, enabling flexible course scheduling and comprehensive academic tracking.

