# Cách Phân Biệt Bài Thi Giữa Kỳ và Cuối Kỳ

## 📋 Tổng Quan

Hiện tại, hệ thống **KHÔNG có cơ chế tự động phân biệt** bài thi giữa kỳ và cuối kỳ. Giáo viên cần phân biệt thông qua các cách sau:

---

## 🔍 Các Cách Phân Biệt Hiện Tại

### 1. **Qua Tên Bài Thi (Title)**

Khi tạo bài thi, giáo viên có thể đặt tên rõ ràng trong trường **Title**:

**Ví dụ:**
- ✅ "Midterm Test - Toán Cao Cấp"
- ✅ "Final Exam - Lập Trình Web"
- ✅ "Bài thi giữa kỳ - Cơ sở dữ liệu"
- ✅ "Bài thi cuối kỳ - Mạng máy tính"

**Ưu điểm:**
- Dễ nhận biết khi xem danh sách bài thi
- Linh hoạt, giáo viên tự đặt tên

**Nhược điểm:**
- Không có cơ chế tự động
- Phụ thuộc vào giáo viên đặt tên đúng

---

### 2. **Qua Loại Bài Thi (TestType)**

Model `OnlineTest` có trường `TestType` với 3 giá trị:

| TestType | Mô tả | Sử dụng |
|----------|-------|---------|
| **Quiz** | Bài kiểm tra trắc nghiệm | Kiểm tra thường xuyên, bài tập nhỏ |
| **Assignment** | Bài tập | Bài tập về nhà, dự án |
| **Exam** | Bài thi | Có thể dùng cho giữa kỳ hoặc cuối kỳ |

**Lưu ý:** `TestType = "Exam"` không phân biệt được giữa giữa kỳ và cuối kỳ.

---

### 3. **Qua Thời Gian Tổ Chức**

Giáo viên có thể phân biệt dựa vào thời gian:

- **Bài thi giữa kỳ:** Thường tổ chức vào giữa học kỳ
- **Bài thi cuối kỳ:** Thường tổ chức vào cuối học kỳ

**Lưu ý:** Đây chỉ là quy ước, không có ràng buộc trong hệ thống.

---

## 📊 Điểm Số Giữa Kỳ và Cuối Kỳ

### Cách Nhập Điểm

Điểm giữa kỳ (`MidtermScore`) và cuối kỳ (`FinalScore`) được giáo viên **nhập thủ công** trong trang **Manage Grades**, không tự động từ kết quả bài thi online.

**Quy trình:**
1. Giáo viên tạo bài thi online (Quiz/Exam/Assignment)
2. Sinh viên làm bài và nộp bài
3. Giáo viên chấm điểm (tự động cho Quiz, thủ công cho Assignment)
4. Giáo viên vào **Manage Grades** → Nhập điểm giữa kỳ/cuối kỳ thủ công
5. Hệ thống tự động tính điểm trung bình

**Công thức tính điểm trung bình:**
```
AverageScore = (AttendanceScore × 10%) + (MidtermScore × 30%) + (FinalScore × 60%)
```

---

## ⚠️ Hạn Chế Hiện Tại

1. **Không có trường phân biệt rõ ràng:**
   - Không có trường `ExamType` (Midterm/Final) trong `OnlineTest`
   - Phải dựa vào tên bài thi để phân biệt

2. **Không tự động liên kết:**
   - Điểm từ bài thi online không tự động chuyển vào `MidtermScore` hoặc `FinalScore`
   - Giáo viên phải nhập lại điểm thủ công

3. **Khó quản lý:**
   - Khó lọc/tìm kiếm bài thi theo loại (giữa kỳ/cuối kỳ)
   - Khó thống kê điểm số theo loại bài thi

---

## 💡 Đề Xuất Cải Tiến

### Giải Pháp 1: Thêm Trường `ExamType`

Thêm trường mới vào model `OnlineTest`:

```csharp
[StringLength(20)]
public string? ExamType { get; set; } // null, "Midterm", "Final"
```

**Lợi ích:**
- Phân biệt rõ ràng bài thi giữa kỳ và cuối kỳ
- Dễ lọc/tìm kiếm
- Có thể tự động hóa việc nhập điểm

### Giải Pháp 2: Tự Động Liên Kết Điểm

Khi giáo viên chấm điểm bài thi online, hệ thống có thể tự động:
- Nếu `ExamType = "Midterm"` → Cập nhật `MidtermScore` trong bảng `Grade`
- Nếu `ExamType = "Final"` → Cập nhật `FinalScore` trong bảng `Grade`

**Lợi ích:**
- Giảm công việc thủ công
- Tránh sai sót khi nhập điểm
- Đồng bộ dữ liệu tự động

---

## 📝 Hướng Dẫn Sử Dụng Cho Giáo Viên

### Khi Tạo Bài Thi:

1. **Đặt tên rõ ràng:**
   ```
   ✅ "Midterm Test - [Tên môn học]"
   ✅ "Final Exam - [Tên môn học]"
   ```

2. **Chọn TestType phù hợp:**
   - Dùng `Exam` cho bài thi chính thức
   - Dùng `Quiz` cho kiểm tra thường xuyên

3. **Ghi chú trong Description:**
   ```
   "Bài thi giữa kỳ - Thời gian: 90 phút - Điểm: 30%"
   ```

### Khi Nhập Điểm:

1. Vào **My Courses** → Chọn lớp môn học
2. Click **Manage Grades**
3. Nhập điểm giữa kỳ và cuối kỳ vào các cột tương ứng
4. Hệ thống tự động tính điểm trung bình

---

## 🔗 Liên Quan

- [Cách Tính GPA](./README.md#cách-tính-gpa)
- [Quản Lý Điểm Số](./README.md#quản-lý-điểm-số)
- [Model OnlineTest](../Models/OnlineTest.cs)
- [Model Grade](../Models/Grade.cs)

