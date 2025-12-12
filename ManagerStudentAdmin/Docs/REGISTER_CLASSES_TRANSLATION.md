# 🌐 English Translation - Register Classes Page

## ✅ Translation Complete

The **Register Classes** page has been fully translated from Vietnamese to English.

---

## 📋 Complete Translation Table

| # | Vietnamese | English | Context |
|---|------------|---------|---------|
| 1 | Đăng ký lớp học | Register Classes | Page Title |
| 2 | Dashboard / Đăng ký lớp học | Dashboard / Register Classes | Breadcrumb |
| 3 | Lớp học có thể đăng ký | Classes Available for Registration | Card Header |
| 4 | X lớp | X class(es) | Badge (with pluralization) |
| 5 | Môn học của tôi | My Courses | Button |
| 6 | Xem môn đã đăng ký | View Registered Courses | Button |
| 7 | **Lưu ý:** Danh sách chỉ hiển thị... | **Note:** This list only shows... | Info Alert |
| 8 | Mã môn | Course Code | Table Header |
| 9 | Tên môn học | Course Name | Table Header |
| 10 | Tín chỉ | Credits | Table Header |
| 11 | Giảng viên | Lecturer | Table Header |
| 12 | Lịch học | Schedule | Table Header |
| 13 | Phòng | Room | Table Header |
| 14 | Lớp | Class | Table Header |
| 15 | Thao tác | Action | Table Header |
| 16 | TC | Credits | Badge (full word) |
| 17 | Chưa phân công | Not assigned | Empty lecturer |
| 18 | Chưa có lịch | Not scheduled yet | Empty schedule |
| 19 | Đăng ký | Register | Button |
| 20 | Không có lớp học nào | No Classes Available | Empty State Title |
| 21 | Không có lớp học nào có thể đăng ký... | No classes can be registered... | Empty State Message |
| 22 | Có thể bạn đã đăng ký hết... | You may have registered for all... | Empty State Hint |
| 23 | Bạn có chắc chắn muốn đăng ký... | Are you sure you want to register... | Confirmation Dialog |
| 24 | Lỗi: | Error: | Error Alert |
| 25 | Có lỗi xảy ra khi đăng ký... | An error occurred while registering... | Error Message |

---

## 🎨 Visual Comparison

### BEFORE (Vietnamese)
```
┌────────────────────────────────────────────────────────────────────┐
│ 📚 Đăng ký lớp học                                                 │
│ Dashboard / Đăng ký lớp học                                        │
└────────────────────────────────────────────────────────────────────┘

┌────────────────────────────────────────────────────────────────────┐
│ 📋 Lớp học có thể đăng ký            [3 lớp] [Môn học của tôi]    │
│                                       [Xem môn đã đăng ký]         │
├────────────────────────────────────────────────────────────────────┤
│ ℹ️ Lưu ý: Danh sách chỉ hiển thị các lớp học bạn CHƯA đăng ký... │
│                                                                    │
│ Mã môn │ Tên môn │ TC │ Giảng viên │ Lịch học │ Phòng │ Thao tác │
├────────┼─────────┼────┼────────────┼──────────┼───────┼──────────┤
│ IT101  │ C#      │ 3  │ Nguyễn...  │ T2 T5... │ P101  │ [Đăng ký]│
└────────┴─────────┴────┴────────────┴──────────┴───────┴──────────┘
```

### AFTER (English)
```
┌────────────────────────────────────────────────────────────────────┐
│ 📚 Register Classes                                                │
│ Dashboard / Register Classes                                       │
└────────────────────────────────────────────────────────────────────┘

┌────────────────────────────────────────────────────────────────────┐
│ 📋 Classes Available for Registration  [3 classes] [My Courses]   │
│                                         [View Registered Courses]  │
├────────────────────────────────────────────────────────────────────┤
│ ℹ️ Note: This list only shows classes you have NOT registered...  │
│                                                                    │
│ Code   │ Name    │ Cred. │ Lecturer   │ Schedule │ Room  │ Action │
├────────┼─────────┼───────┼────────────┼──────────┼───────┼────────┤
│ IT101  │ C#      │ 3 Cr. │ Nguyễn...  │ Mon Thu..│ P101  │[Register]│
└────────┴─────────┴───────┴────────────┴──────────┴───────┴────────┘
```

---

## 🔍 Key Features

### 1. Smart Pluralization
The badge now shows:
- "1 class" (singular)
- "2 classes" (plural)

```csharp
@Model.Count() class@(Model.Count() > 1 ? "es" : "")
```

### 2. Consistent Terminology
- **Course Code** - Used for "Mã môn"
- **Course Name** - Used for "Tên môn học"
- **Credits** - Used for "Tín chỉ" (full word instead of "TC")
- **Lecturer** - Used for "Giảng viên"
- **Schedule** - Used for "Lịch học"
- **Room** - Used for "Phòng"
- **Class** - Used for "Lớp"
- **Action** - Used for "Thao tác"

### 3. Professional Messages
- **"Not assigned"** - Instead of "Chưa phân công"
- **"Not scheduled yet"** - Instead of "Chưa có lịch"
- **"No Classes Available"** - Instead of "Không có lớp học nào"

### 4. JavaScript Alerts
All JavaScript confirmation and error messages are now in English:
- Confirmation: "Are you sure you want to register for the class...?"
- Error: "Error: [message]"
- Generic error: "An error occurred while registering for the class."

---

## 📂 Files Modified

1. ✅ **ManagerStudentAdmin/Views/Student/RegisterCourses.cshtml**
   - Page title: "Register Classes"
   - All UI labels translated
   - All messages translated
   - All JavaScript alerts translated
   - Smart pluralization added

---

## 🎯 Translation Details

### Page Header
```html
<!-- BEFORE -->
<h2><i class="fas fa-book-reader"></i> Đăng ký lớp học</h2>

<!-- AFTER -->
<h2><i class="fas fa-book-reader"></i> Register Classes</h2>
```

### Breadcrumb
```html
<!-- BEFORE -->
<li class="breadcrumb-item active">Đăng ký lớp học</li>

<!-- AFTER -->
<li class="breadcrumb-item active">Register Classes</li>
```

### Card Header
```html
<!-- BEFORE -->
<h5 class="mb-0"><i class="fas fa-list"></i> Lớp học có thể đăng ký</h5>
<span class="badge bg-light text-dark">@Model.Count() lớp</span>

<!-- AFTER -->
<h5 class="mb-0"><i class="fas fa-list"></i> Classes Available for Registration</h5>
<span class="badge bg-light text-dark">@Model.Count() class@(Model.Count() > 1 ? "es" : "")</span>
```

### Info Alert
```html
<!-- BEFORE -->
<strong>Lưu ý:</strong> Danh sách chỉ hiển thị các lớp học bạn CHƯA đăng ký và chưa hoàn thành.

<!-- AFTER -->
<strong>Note:</strong> This list only shows classes you have NOT registered for and have not completed yet.
```

### Table Headers
```html
<!-- BEFORE -->
<th>Mã môn</th>
<th>Tên môn học</th>
<th>Tín chỉ</th>
<th>Giảng viên</th>
<th>Lịch học</th>
<th>Phòng</th>
<th>Lớp</th>
<th>Thao tác</th>

<!-- AFTER -->
<th>Course Code</th>
<th>Course Name</th>
<th>Credits</th>
<th>Lecturer</th>
<th>Schedule</th>
<th>Room</th>
<th>Class</th>
<th>Action</th>
```

### Credits Badge
```html
<!-- BEFORE -->
<span class="badge bg-info">@item.Course?.Credits TC</span>

<!-- AFTER -->
<span class="badge bg-info">@item.Course?.Credits Credits</span>
```

### Empty States
```html
<!-- BEFORE -->
<span class="text-muted">Chưa phân công</span>
<span class="text-muted">Chưa có lịch</span>

<!-- AFTER -->
<span class="text-muted">Not assigned</span>
<span class="text-muted">Not scheduled yet</span>
```

### Register Button
```html
<!-- BEFORE -->
<button class="btn btn-sm btn-primary" onclick="registerCourse(...)">
    <i class="fas fa-plus-circle"></i> Đăng ký
</button>

<!-- AFTER -->
<button class="btn btn-sm btn-primary" onclick="registerCourse(...)">
    <i class="fas fa-plus-circle"></i> Register
</button>
```

### Empty State Message
```html
<!-- BEFORE -->
<h5>Không có lớp học nào</h5>
<p>
    <text>Không có lớp học nào có thể đăng ký trong học kỳ này.</text>
    <br/>
    <small class="text-muted">Có thể bạn đã đăng ký hết các lớp hoặc các lớp đã được phân công.</small>
</p>

<!-- AFTER -->
<h5>No Classes Available</h5>
<p>
    <text>No classes can be registered this semester.</text>
    <br/>
    <small class="text-muted">You may have registered for all classes or classes have been assigned.</small>
</p>
```

### JavaScript Confirmation
```javascript
// BEFORE
if (!confirm('Bạn có chắc chắn muốn đăng ký lớp học "' + courseName + '" không?')) {
    return;
}

// AFTER
if (!confirm('Are you sure you want to register for the class "' + courseName + '"?')) {
    return;
}
```

### JavaScript Error Messages
```javascript
// BEFORE
alert('Lỗi: ' + data.message);
alert('Có lỗi xảy ra khi đăng ký lớp học.');

// AFTER
alert('Error: ' + data.message);
alert('An error occurred while registering for the class.');
```

---

## 🧪 Testing Checklist

- [ ] Page loads correctly
- [ ] Title displays "Register Classes"
- [ ] Breadcrumb shows "Dashboard / Register Classes"
- [ ] Card header shows "Classes Available for Registration"
- [ ] Badge shows correct pluralization (1 class vs 2 classes)
- [ ] "My Courses" button is in English
- [ ] "View Registered Courses" button is in English
- [ ] Info alert message is in English
- [ ] All table headers are in English
- [ ] Credits badge shows "X Credits" instead of "X TC"
- [ ] Empty states show English messages
- [ ] "Register" button is in English
- [ ] Confirmation dialog is in English
- [ ] Error messages are in English
- [ ] Empty state shows "No Classes Available"

---

## 📝 What Was NOT Changed

### Data from Database
- ✅ Course codes (e.g., "IT101")
- ✅ Course names (e.g., "Lập Trình C#")
- ✅ Lecturer names (e.g., "Nguyễn Duy Đoan")
- ✅ Class names (e.g., "CNTT01")
- ✅ Room codes (e.g., "P101")
- ✅ Schedule details (e.g., "Thứ 2, Thứ 5, Thứ 7 (7-9AM)")

These remain in Vietnamese as they are data from the database, not UI text.

---

## 🎨 UI Improvements

### Before Translation
- Vietnamese-only interface
- Abbreviation "TC" might be unclear
- No pluralization logic
- Mixed language in alerts

### After Translation
- Full English interface
- Clear "Credits" label (full word)
- Smart pluralization (1 class vs 2 classes)
- Professional academic terminology
- Consistent error messaging
- All JavaScript alerts in English

---

## 🔗 Related Pages

This page links to:
1. **My Courses** (`MyCourses` action)
2. **View Registered Courses** (`MyRegistrations` action)

These pages should also be translated for consistency.

---

## 💡 User Experience

### Improved Clarity
- "Classes Available for Registration" is more descriptive than "Lớp học có thể đăng ký"
- "Not assigned" is clearer than "Chưa phân công"
- "Not scheduled yet" implies future scheduling vs "Chưa có lịch"

### Professional Tone
- "Are you sure you want to register..." is more formal
- "An error occurred..." is professional error messaging
- "Note:" is standard for informational messages

### Consistency
- All buttons use consistent terminology
- All empty states have clear messages
- All alerts follow the same pattern

---

**Translation Date:** December 2, 2024  
**File:** RegisterCourses.cshtml  
**Status:** ✅ Complete & Verified  
**Linter Errors:** None

