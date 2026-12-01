using Microsoft.EntityFrameworkCore;
using QuizMaster.Data;
using QuizMaster.Models;
using QuizMaster.ViewModels;

namespace QuizMaster.Services;

public class LeaderboardService : ILeaderboardService
{
    private readonly ApplicationDbContext _db;

    public LeaderboardService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task RebuildForExamAsync(int examId)
    {
        var existing = await _db.Leaderboards
            .Where(l => l.ExaminationId == examId)
            .ToListAsync();

        if (existing.Count > 0)
        {
            _db.Leaderboards.RemoveRange(existing);
        }

        var results = await _db.Results
            .AsNoTracking()
            .Where(r => r.ExamId == examId && r.IsPublished)
            .ToListAsync();

        var ordered = results
            .OrderByDescending(r => r.ObtainedMarks)
            .ThenBy(r => r.TimeTakenSeconds)
            .ThenBy(r => r.ExaminedAt)
            .ToList();

        for (var index = 0; index < ordered.Count; index++)
        {
            var result = ordered[index];
            _db.Leaderboards.Add(new Leaderboard
            {
                ExaminationId = examId,
                StudentId = result.StudentId,
                ResultId = result.Id,
                RankNo = index + 1,
                ObtainedMarks = result.ObtainedMarks,
                Percentage = result.Percentage,
                TimeTakenSeconds = result.TimeTakenSeconds,
                UpdatedDate = DateTime.UtcNow
            });
        }

        await _db.SaveChangesAsync();
    }

    public async Task<LeaderboardViewModel> GetLeaderboardAsync(
        int? examId,
        int? classGroupId,
        int? subjectId,
        string? currentStudentId)
    {
        var model = new LeaderboardViewModel
        {
            ExaminationId = examId,
            ClassGroupId = classGroupId,
            SubjectId = subjectId
        };

        List<Result> results;

        if (examId.HasValue)
        {
            var exam = await _db.Examinations
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == examId.Value);

            model.ExamName = exam?.Name ?? "Exam Leaderboard";

            results = await _db.Results
                .AsNoTracking()
                .Include(r => r.Student)
                    .ThenInclude(u => u!.StudentProfile)
                        .ThenInclude(p => p!.ClassGroup)
                .Where(r => r.ExamId == examId.Value && r.IsPublished)
                .ToListAsync();
        }
        else
        {
            var query = _db.Results
                .AsNoTracking()
                .Include(r => r.Exam)
                .Include(r => r.Student)
                    .ThenInclude(u => u!.StudentProfile)
                        .ThenInclude(p => p!.ClassGroup)
                .Where(r => r.IsPublished)
                .AsQueryable();

            if (classGroupId.HasValue)
            {
                query = query.Where(r => r.Exam!.ClassGroupId == classGroupId.Value);
            }

            if (subjectId.HasValue)
            {
                query = query.Where(r => r.Exam!.SubjectId == subjectId.Value);
            }

            results = await query.ToListAsync();
        }

        var ordered = results
            .OrderByDescending(r => r.ObtainedMarks)
            .ThenBy(r => r.TimeTakenSeconds)
            .ThenBy(r => r.ExaminedAt)
            .ToList();

        // Ranks are calculated from the full published list, then narrowed to one student
        // when a student is signed in. Admins pass null and therefore see every student.
        for (var index = 0; index < ordered.Count; index++)
        {
            var result = ordered[index];

            if (currentStudentId is not null && result.StudentId != currentStudentId)
            {
                continue;
            }

            model.Entries.Add(new LeaderboardEntry
            {
                RankNo = index + 1,
                StudentName = string.IsNullOrWhiteSpace(result.Student?.FullName)
                    ? result.Student?.Email ?? "Student"
                    : result.Student.FullName,
                ClassGroupName = result.Student?.StudentProfile?.ClassGroup?.Name ?? "-",
                ObtainedMarks = result.ObtainedMarks,
                Percentage = result.Percentage,
                TimeTakenSeconds = result.TimeTakenSeconds,
                IsCurrentUser = currentStudentId is not null && result.StudentId == currentStudentId
            });
        }

        return model;
    }
}
