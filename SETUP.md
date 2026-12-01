# Setup Guide — Quiz Master

## 1. Prerequisites

- Visual Studio 2022 with the **ASP.NET and web development** workload, or .NET 8 SDK
- SQL Server / SQL Server Express (the supplied instance is `MAURYA\SQLEXPRESS`)
- .NET 8 EF Core local tool (restore from the included tool manifest)

## 2. Restore and build

```powershell
cd "D:\Project No\Quiz Master"
dotnet tool restore
dotnet restore "Quiz Master.csproj"
dotnet build "Quiz Master.csproj"
```

## 3. Configure the database connection

Edit `appsettings.json`:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=MAURYA\\SQLEXPRESS;Database=QuizMasterMvcDb;User Id=Maurya;Password=sa_123;TrustServerCertificate=True;Encrypt=False;MultipleActiveResultSets=True;"
}
```

For Windows authentication instead:

```json
"DefaultConnection": "Server=MAURYA\\SQLEXPRESS;Database=QuizMasterMvcDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True;"
```

> **Important:** the original `QuizMasterDb` on this machine already contains legacy tables from the earlier project. This application deliberately uses a new database, `QuizMasterMvcDb`, so that existing data is not modified. Change only the `Database=` value if you want a different database name.

### Avoid storing credentials in source control

```powershell
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=...;Database=QuizMasterMvcDb;..."
dotnet user-secrets set "Seed:AdminPassword" "YourStrongAdminPassword"
dotnet user-secrets set "Seed:StudentPassword" "YourStrongStudentPassword"
```

User secrets override `appsettings.json` on your machine.

## 4. Apply migrations

Migrations are applied automatically at startup by `DbInitializer.SeedAsync`. To apply them manually:

```powershell
dotnet dotnet-ef database update
```

To create a new migration after model changes:

```powershell
dotnet dotnet-ef migrations add <MigrationName>
dotnet dotnet-ef database update
```

## 5. Run the application

In Visual Studio, select the **http** launch profile and press F5 (`http://localhost:5155`), or:

```powershell
dotnet run --no-launch-profile --urls http://localhost:5155
```

On first startup the app:

1. Creates `QuizMasterMvcDb` if needed
2. Applies `InitialCreate`
3. Creates roles, seed users, class groups, subjects, questions and live exams

A warning such as `Failed to determine the https port for redirect` is harmless when running only the HTTP profile.

## 6. Log in

| Role | Email | Password |
| --- | --- | --- |
| Admin | `admin@quizmaster.com` | `Admin@123` |
| Student | `student@quizmaster.com` | `Student@123` |

Admin lands on `/Admin`; students land on `/Student`.

## 7. Create an exam with manual questions (admin)

1. Log in as the admin.
2. Go to **Examinations → New Examination**.
3. Choose the class group and quiz type (subject-wise or all subjects).
4. In **Select Questions Manually**, tick the exact questions you want. You can search and filter by class group/subject.
5. **Total Questions** and **Total Marks** update automatically from your selection; set marks per question as needed.
6. Save the exam. No questions are picked or generated automatically.

If an exam already has student attempts, its question list is locked; other exam details can still be edited.

## 8. Try the exam flow

1. Log in as the demo student.
2. Select **Class 6 to 8** on the dashboard if it is not already set.
3. Open **Browse Exams**, then **Start Exam** on any live exam.
4. Answer questions; selections autosave every time you choose an option.
5. Use **Mark for review** and question navigation, then **Submit Exam**.
6. View the result, then check **Examination History** and **Leaderboard**.
7. Start the same exam again — the student is redirected to the existing result instead of getting a second attempt.

## 9. Excel question import

Admin → **Questions** → **Import** → **Download Template**.

Required columns (case-insensitive):

| Column | Notes |
| --- | --- |
| Class Group | Name or code, e.g. `Class 6 to 8` or `6-8` |
| Subject | Name or code belonging to that class group |
| Question | Question text |
| Option A | First option |
| Option B | Second option |
| Option C | Third option |
| Option D | Fourth option |
| Correct Option | `A`, `B`, `C`, `D` or `1`–`4` |
| Difficulty | Optional: `Easy`, `Medium`, `Hard` (default `Medium`) |
| Explanation | Optional |

Rows with unknown groups/subjects, missing options or invalid correct answers are reported and skipped; valid rows are imported.

## 10. YouTube video playlist

### Admin

1. Log in as the admin and open **Video Playlist** from the sidebar.
2. Click **Add Video** and enter a title, a YouTube link and an optional description.
3. Optionally select a class group and subject, set the playlist order and leave **Active** checked.
4. Use the up/down arrows to reorder, **Hide/Show** to control student visibility, and **Edit/Delete** as needed.

Supported link formats include `youtube.com/watch?v=VIDEO_ID`, `youtu.be/VIDEO_ID`, `youtube.com/shorts/VIDEO_ID`, `youtube.com/live/VIDEO_ID` and `youtube.com/embed/VIDEO_ID`. The app extracts the 11-character video ID and embeds it with YouTube's privacy-enhanced domain. No video files are uploaded to the server.

### Student

1. Log in as the student and open **Video Playlist** from the sidebar or dashboard.
2. The list defaults to the student's class group; use the filters to view **All classes**, another group or a subject.
3. Select a video from the playlist to play it in the embedded player, or use **Watch on YouTube**.

## 11. Verification performed

- `dotnet build` — 0 warnings, 0 errors
- Migrations `20261124171746_InitialCreate` and `20261126162113_VideoPlaylist` applied successfully
- Admin and student login, role redirects and protected pages verified
- Full exam flow verified: start → autosave → submit → result → leaderboard
- Duplicate attempt prevention verified
- Manual exam question selection verified on create and edit; no automatic question assignment
- Result page **Print Result** button and print stylesheet verified
- Excel template download verified
- Seed counts verified: 2 users, 2 roles, 4 class groups, 21 subjects, 63 questions, 6 examinations
- Admin playlist create/list/delete verified
- Student playlist filtering and embedded YouTube player verified
- Leaderboard verified: admin sees all students; each student sees only their own published rows with original ranks
