using Microsoft.EntityFrameworkCore;
using QuizMaster.Data;
using QuizMaster.Models;
using QuizMaster.ViewModels;

namespace QuizMaster.Services;

public class DashboardService : IDashboardService
{
    private readonly ApplicationDbContext _db;
    private readonly IResultService _results;
    private readonly ILeaderboardService _leaderboard;
    private readonly IExamService _exams;

    public DashboardService(
        ApplicationDbContext db,
        IResultService results,
        ILeaderboardService leaderboard,
        IExamService exams)
    {
        _db = db;
        _results = results;
        _leaderboard = leaderboard;
        _exams = exams;
    }

    public async Task<AdminDashboardViewModel> GetAdminDashboardAsync()
    {
        var now = DateTime.UtcNow;
        var model = new AdminDashboardViewModel();

        var studentRoleId = await _db.Roles
            .Where(r => r.Name == "Student")
            .Select(r => r.Id)
            .FirstOrDefaultAsync();

        model.TotalStudents = studentRoleId is null
            ? 0
            : await _db.UserRoles.CountAsync(ur => ur.RoleId == studentRoleId);

        model.TotalQuestions = await _db.Questions.CountAsync();
        model.TotalSubjects = await _db.Subjects.CountAsync();
        model.TotalExaminations = await _db.Examinations.CountAsync();
        model.TotalAttempts = await _db.ExamAttempts.CountAsync();
        model.ActiveCompetitions = await _db.Examinations.CountAsync(e =>
            e.IsPublished &&
            e.Status != ExamStatus.Cancelled &&
            e.StartAt <= now &&
            e.EndAt >= now);

        var recent = await _results.GetResultsAsync(null, null, 1, 5);
        model.RecentResults.AddRange(recent);

        var top = await _leaderboard.GetLeaderboardAsync(null, null, null, null);
        model.TopStudents.AddRange(top.Entries.Take(5));

        var attemptDates = await _db.ExamAttempts
            .AsNoTracking()
            .Select(a => a.StartedAt)
            .ToListAsync();

        var monthStart = new DateTime(now.Year, now.Month, 1);
        for (var offset = 5; offset >= 0; offset--)
        {
            var start = monthStart.AddMonths(-offset);
            var end = start.AddMonths(1);
            model.MonthlyAttempts.Add(new ChartPoint
            {
                Label = start.ToString("MMM yyyy"),
                Value = attemptDates.Count(date => date >= start && date < end)
            });
        }

        var resultRows = await _db.Results
            .AsNoTracking()
            .Include(r => r.Exam)
                .ThenInclude(e => e!.ClassGroup)
            .Include(r => r.Exam)
                .ThenInclude(e => e!.Subject)
            .Include(r => r.Student)
            .ToListAsync();

        model.SubjectPerformance.AddRange(resultRows
            .GroupBy(r => r.Exam?.SubjectId is null ? "All Subjects" : r.Exam!.Subject!.Name)
            .Select(group => new ChartPoint
            {
                Label = group.Key,
                Value = Math.Round(group.Average(result => result.Percentage), 2)
            })
            .OrderByDescending(point => point.Value)
            .Take(8));

        model.ClassPerformance.AddRange(resultRows
            .GroupBy(r => r.Exam?.ClassGroup?.Name ?? "-")
            .Select(group => new ChartPoint
            {
                Label = group.Key,
                Value = Math.Round(group.Average(result => result.Percentage), 2)
            })
            .OrderByDescending(point => point.Value));

        model.StudentPerformance.AddRange(resultRows
            .GroupBy(r => r.StudentId)
            .Select(group => new ChartPoint
            {
                Label = string.IsNullOrWhiteSpace(group.First().Student?.FullName)
                    ? group.First().Student?.Email ?? "Student"
                    : group.First().Student!.FullName,
                Value = Math.Round(group.Average(result => result.Percentage), 2)
            })
            .OrderByDescending(point => point.Value)
            .Take(5));

        return model;
    }

    public async Task<StudentDashboardViewModel> GetStudentDashboardAsync(string studentId)
    {
        var user = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == studentId);

        var profile = await _db.StudentProfiles
            .AsNoTracking()
            .Include(p => p.ClassGroup)
            .FirstOrDefaultAsync(p => p.UserId == studentId);

        var historyPage = await _results.GetResultsAsync(null, null, 1, 1000, studentId);
        var history = historyPage.ToList();

        var available = await _exams.GetAvailableExamsAsync(studentId, profile?.ClassGroupId);
        var leaderboard = await _leaderboard.GetLeaderboardAsync(
            null,
            profile?.ClassGroupId,
            null,
            studentId);

        return new StudentDashboardViewModel
        {
            FullName = string.IsNullOrWhiteSpace(user?.FullName) ? user?.Email ?? "Student" : user!.FullName,
            ClassGroupId = profile?.ClassGroupId,
            ClassGroupName = profile?.ClassGroup?.Name ?? "Not selected",
            TotalExamsAttempted = history.Count,
            AveragePercentage = history.Count == 0
                ? 0m
                : Math.Round(history.Average(result => result.Percentage), 2),
            BestScore = history.Count == 0 ? 0 : history.Max(result => result.ObtainedMarks),
            AvailableExams = available,
            RecentResults = history.Take(5).Select(result => new StudentHistoryItem
            {
                ResultId = result.ResultId,
                ExamId = result.ExamId,
                ExamName = result.ExamName,
                ClassGroupName = result.ClassGroupName,
                SubjectName = result.SubjectName,
                ExaminedAt = result.ExaminedAt,
                TotalMarks = result.TotalMarks,
                ObtainedMarks = result.ObtainedMarks,
                Percentage = result.Percentage,
                Status = result.Status,
                IsPublished = result.IsPublished
            }).ToList(),
            Leaderboard = leaderboard.Entries.Take(10).ToList()
        };
    }
}
