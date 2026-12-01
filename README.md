# Quiz Master — Online Quiz & Examination Competition System

A complete ASP.NET Core MVC application for conducting online quizzes and examination competitions for school classes. It supports two roles (**Admin** and **Student**), class-group-based exams, timed attempts with autosave, server-side marking, persistent results/history, leaderboards, dashboards and Excel question import.

The public home page includes a responsive image slider and a clear description of the online quiz workflow.

## Tech stack

- ASP.NET Core MVC on **.NET 8 LTS**
- C#, Razor, Bootstrap 5, HTML5, CSS3, JavaScript, jQuery
- SQL Server with **EF Core 8 Code First** migrations
- ASP.NET Core Identity (roles, password policies, lockout, anti-forgery)
- ClosedXML for Excel import/template generation
- Chart.js (CDN) for dashboard charts
- Dependency-injected service layer (`IExamService`, `IResultService`, `ILeaderboardService`, `IDashboardService`, `IQuestionImportService`)

## Main features

### Admin
- Dashboard with attempt trends, subject/class/student performance and top students
- Full CRUD for class groups, subjects, questions and examinations
- Exam schedules and All Subjects / Subject-wise quiz creation with **manual question selection** — no questions are added automatically
- Student account creation/editing
- All results with publish/unpublish control, answer review and **print option**
- Excel question template download and bulk import
- YouTube video playlist management: add, edit, reorder, hide/show and delete videos by URL

### Student
- Registration, login, profile and class-group selection
- Available exams filtered by class group and subject
- Timed exam UI with question navigation, mark-for-review, autosave and duplicate-attempt prevention
- Result review after submission (correct answers hidden until submission)
- Permanent examination history and overall/exam-specific leaderboard (students see only their own ranks; admins see all students)
- Class/subject-filtered YouTube playlist with an embedded player

## Class groups

| Code | Name |
| --- | --- |
| `6-8` | Class 6 to 8 |
| `9-10` | Class 9 to 10 |
| `11-12` | Class 11 to 12 |
| `OTHER` | Other Classes |

## Seed data

On first run, `DbInitializer.SeedAsync` applies migrations and creates:

- Roles: `Admin`, `Student`
- Users: `admin@quizmaster.com` / `Admin@123`, `student@quizmaster.com` / `Student@123`
- 4 class groups, 21 subjects, 63 questions (4 options each), 252 options
- 6 live examinations with schedules (All Subjects and subject-wise quizzes for the three school groups)

> Change the seed passwords in `appsettings.json` before sharing or deploying.

## Project structure

```text
Controllers/     MVC controllers for admin, exams, results, leaderboard, account
Data/            ApplicationDbContext, EF configuration, DbInitializer
Migrations/      InitialCreate migration and model snapshot
Models/          Domain entities, enums, ApplicationUser
Services/        Interfaces + implementations for exam/result/leaderboard/dashboard/import logic
ViewModels/      Strongly typed view models, pagination
Views/           Razor views, shared layout, alerts, pagination, validation
wwwroot/css/     Global responsive styling
wwwroot/js/      Client-side exam timer, autosave and navigation
```

## Security notes

- Role-based authorization on all admin/student controllers
- Anti-forgery tokens on all state-changing POSTs, including JSON autosave
- Server-side answer marking and result calculation
- Correct answers are never sent to the browser during an exam
- One active/completed attempt per student per exam
- Only active playlist videos are returned to students; iframe sources are built from a validated 11-character YouTube ID
- Leaderboard rows are filtered by the signed-in student; admin requests keep the full list
- Unique constraints and check constraints in the database

See [SETUP.md](SETUP.md) for installation and configuration instructions.
