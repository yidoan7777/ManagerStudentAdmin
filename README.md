# ManagerStudentAdmin

A comprehensive student management system built with ASP.NET Core MVC, featuring multi-language support (Vietnamese/English), role-based access control, and comprehensive academic management features.

## Features

- **Multi-language Support**: Vietnamese and English interface
- **Role-based Access Control**: Admin, Teacher, and Student roles
- **Course Management**: Create and manage courses, classes, and registrations
- **Grade Management**: Track student grades and GPA
- **Online Testing**: Create and manage online tests with automatic grading
- **Attendance Tracking**: Monitor student attendance
- **Notification System**: Real-time notifications for users
- **Semester Management**: Organize academic semesters

## Technology Stack

- **Framework**: ASP.NET Core 9.0 MVC
- **Database**: SQL Server with Entity Framework Core
- **Authentication**: ASP.NET Core Identity
- **Frontend**: Bootstrap, jQuery

## Getting Started

### Prerequisites

- .NET 9.0 SDK
- SQL Server
- Visual Studio 2022 or VS Code

### Installation

1. Clone the repository
```bash
git clone https://github.com/your-username/ManagerStudentAdmin.git
```

2. Update connection string in `appsettings.json`

3. Run migrations
```bash
dotnet ef database update
```

4. Run the application
```bash
dotnet run
```

## Project Structure

```
ManagerStudentAdmin/
├── Controllers/          # MVC Controllers
├── Models/              # Data Models
├── Views/               # Razor Views
├── Data/                # DbContext and Database Initialization
├── Services/            # Business Logic Services
├── Migrations/          # Entity Framework Migrations
└── wwwroot/             # Static files (CSS, JS, images)
```

## License

This project is licensed under the MIT License.

