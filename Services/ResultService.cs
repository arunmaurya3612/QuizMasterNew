using Microsoft.EntityFrameworkCore;
using QuizMaster.Data;
using QuizMaster.Models;
using QuizMaster.ViewModels;

namespace QuizMaster.Services;

public class ResultService : IResultService
{
    private readonly ApplicationDbContext _db;
    private readonly ILeaderboardService _leaderboard;

    public ResultService(ApplicationDbContext db, ILeaderboardService leaderboard)
    {
        _db = db;
        _leaderboard = leaderboard;
    }

    public async Task<int> CalculateAndPersistAsync(int attemptId, bool autoSubmitted)
    {
        var attempt = await _db.ExamAttempts
            .Include(a => a.Exam)
            .FirstOrDefaultAsync(a => a.Id == attemptId)
            ?? throw new KeyNotFoundException($"Exam attempt {attemptId} was not found.");

        var exam = attempt.Exam!;
        var answers = await _db.StudentAnswers
            .Where(a => a.AttemptId == attemptId)
            .ToListAsync();

        var questionIds = answers.Select(a => a.QuestionId).Distinct().ToList();
        var optionCorrectness = await _db.QuestionOptions
            .AsNoTracking()
            .Where(o => questionIds.Contains(o.QuestionId))
            .Select(o => new { o.Id, o.IsCorrect })
            .ToListAsync();

        var correctOptionIds = optionCorrectness
            .Where(o => o.IsCorrect)
            .Select(o => o.Id)
            .ToHashSet();

        foreach (var answer in answers)
        {
            var attempted = answer.SelectedOptionId.HasValue;
            var isCorrect = attempted && correctOptionIds.Contains(answer.SelectedOptionId!.Value);

            answer.IsCorrect = isCorrect;
            answer.MarksObtained = isCorrect
                ? exam.MarksPerQuestion
                : attempted ? -exam.NegativeMarks : 0;
        }

        var totalQuestions = exam.TotalQuestions > 0 ? exam.TotalQuestions : answers.Count;
        var totalMarks = exam.TotalMarks > 0
            ? exam.TotalMarks
            : totalQuestions * exam.MarksPerQuestion;

        var attemptedCount = answers.Count(a => a.SelectedOptionId.HasValue);
        var correctCount = answers.Count(a => a.IsCorrect);
        var incorrectCount = attemptedCount - correctCount;
        var obtainedMarks = answers.Sum(a => a.MarksObtained);
        var percentage = totalMarks == 0
            ? 0m
            : Math.Round(obtainedMarks * 100m / totalMarks, 2);

        var now = DateTime.UtcNow;
        var maximumSeconds = exam.DurationMinutes * 60L;
        var timeTaken = (int)Math.Clamp(
            (long)(now - attempt.StartedAt).TotalSeconds,
            0,
            maximumSeconds);

        var result = await _db.Results.FirstOrDefaultAsync(r => r.AttemptId == attemptId);
        if (result is null)
        {
            result = new Result
            {
                AttemptId = attemptId,
                ExamId = attempt.ExamId,
                StudentId = attempt.StudentId,
                IsPublished = true,
                CreatedDate = now
            };
            _db.Results.Add(result);
        }

        result.TotalQuestions = totalQuestions;
        result.AttemptedQuestions = attemptedCount;
        result.CorrectAnswers = correctCount;
        result.IncorrectAnswers = incorrectCount;
        result.UnansweredQuestions = Math.Max(0, totalQuestions - attemptedCount);
        result.TotalMarks = totalMarks;
        result.ObtainedMarks = obtainedMarks;
        result.Percentage = percentage;
        result.Status = percentage >= exam.PassingPercentage ? ResultStatus.Pass : ResultStatus.Fail;
        result.TimeTakenSeconds = timeTaken;
        result.ExaminedAt = now;
        result.ModifiedDate = now;

        attempt.Status = autoSubmitted ? AttemptStatus.AutoSubmitted : AttemptStatus.Submitted;
        attempt.SubmittedAt = now;
        attempt.SubmittedBySystem = autoSubmitted;
        attempt.TimeTakenSeconds = timeTaken;
        attempt.ModifiedDate = now;

        await _db.SaveChangesAsync();
        await _leaderboard.RebuildForExamAsync(attempt.ExamId);

        return result.Id;
    }

    public async Task<ResultViewModel?> GetResultAsync(int resultId, string? studentId, bool isAdmin = false)
    {
        var result = await _db.Results
            .AsNoTracking()
            .Include(r => r.Attempt)
            .Include(r => r.Student)
            .Include(r => r.Exam)
                .ThenInclude(e => e!.ClassGroup)
            .Include(r => r.Exam)
                .ThenInclude(e => e!.Subject)
            .FirstOrDefaultAsync(r => r.Id == resultId);

        if (result is null)
        {
            return null;
        }

        if (!isAdmin && (studentId is null || result.StudentId != studentId))
        {
            return null;
        }

        var exam = result.Exam!;
        var model = new ResultViewModel
        {
            ResultId = result.Id,
            AttemptId = result.AttemptId,
            ExamId = result.ExamId,
            ExamName = exam.Name,
            StudentName = string.IsNullOrWhiteSpace(result.Student?.FullName)
                ? result.Student?.Email ?? "Student"
                : result.Student.FullName,
            ClassGroupName = exam.ClassGroup?.Name ?? "-",
            SubjectName = exam.SubjectId is null ? "All Subjects" : exam.Subject?.Name ?? "-",
            ExaminedAt = result.ExaminedAt,
            TotalQuestions = result.TotalQuestions,
            AttemptedQuestions = result.AttemptedQuestions,
            CorrectAnswers = result.CorrectAnswers,
            IncorrectAnswers = result.IncorrectAnswers,
            UnansweredQuestions = result.UnansweredQuestions,
            TotalMarks = result.TotalMarks,
            ObtainedMarks = result.ObtainedMarks,
            Percentage = result.Percentage,
            Status = result.Status,
            TimeTakenSeconds = result.TimeTakenSeconds,
            IsPublished = result.IsPublished,
            ShowAnswerReview = isAdmin || exam.ShowAnswerReview
        };

        if (!model.ShowAnswerReview || result.Attempt is null)
        {
            return model;
        }

        var answers = await _db.StudentAnswers
            .AsNoTracking()
            .Where(a => a.AttemptId == result.AttemptId)
            .OrderBy(a => a.DisplayOrder)
            .ToListAsync();

        var questionIds = answers.Select(a => a.QuestionId).Distinct().ToList();
        var questions = await _db.Questions
            .AsNoTracking()
            .Where(q => questionIds.Contains(q.Id))
            .ToListAsync();

        var options = await _db.QuestionOptions
            .AsNoTracking()
            .Where(o => questionIds.Contains(o.QuestionId))
            .OrderBy(o => o.QuestionId)
            .ThenBy(o => o.OptionOrder)
            .ToListAsync();

        var questionMap = questions.ToDictionary(q => q.Id);
        var letters = new[] { "A", "B", "C", "D" };
        var number = 0;

        foreach (var answer in answers)
        {
            number++;
            if (!questionMap.TryGetValue(answer.QuestionId, out var question))
            {
                continue;
            }

            var questionOptions = options.Where(o => o.QuestionId == question.Id).ToList();
            var selected = questionOptions.FirstOrDefault(o => o.Id == answer.SelectedOptionId);
            var correct = questionOptions.FirstOrDefault(o => o.IsCorrect);

            model.Answers.Add(new AnswerReviewItem
            {
                Number = number,
                QuestionTitle = question.Title,
                Options = questionOptions
                    .Select(o => $"{letters[o.OptionOrder - 1]}. {o.OptionText}")
                    .ToList(),
                SelectedOptionText = selected is null
                    ? null
                    : $"{letters[selected.OptionOrder - 1]}. {selected.OptionText}",
                CorrectOptionText = correct is null
                    ? null
                    : $"{letters[correct.OptionOrder - 1]}. {correct.OptionText}",
                IsCorrect = answer.IsCorrect,
                IsAttempted = answer.SelectedOptionId.HasValue,
                MarksObtained = answer.MarksObtained,
                Explanation = question.Explanation
            });
        }

        return model;
    }

    public async Task<PagedList<ResultListItem>> GetResultsAsync(
        string? search,
        int? classGroupId,
        int page,
        int pageSize,
        string? studentId = null)
    {
        var query = _db.Results
            .AsNoTracking()
            .Include(r => r.Student)
            .Include(r => r.Exam)
                .ThenInclude(e => e!.ClassGroup)
            .Include(r => r.Exam)
                .ThenInclude(e => e!.Subject)
            .AsQueryable();

        if (studentId is not null)
        {
            query = query.Where(r => r.StudentId == studentId);
        }

        if (classGroupId.HasValue)
        {
            query = query.Where(r => r.Exam!.ClassGroupId == classGroupId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(r =>
                r.Student!.FullName.Contains(term) ||
                r.Student!.Email!.Contains(term) ||
                r.Exam!.Name.Contains(term));
        }

        var rows = await query
            .OrderByDescending(r => r.ExaminedAt)
            .ToListAsync();

        var items = rows.Select(r => new ResultListItem
        {
            ResultId = r.Id,
            ExamId = r.ExamId,
            ExamName = r.Exam?.Name ?? "-",
            StudentName = string.IsNullOrWhiteSpace(r.Student?.FullName)
                ? r.Student?.Email ?? "Student"
                : r.Student!.FullName,
            ClassGroupName = r.Exam?.ClassGroup?.Name ?? "-",
            SubjectName = r.Exam?.SubjectId is null ? "All Subjects" : r.Exam?.Subject?.Name ?? "-",
            ExaminedAt = r.ExaminedAt,
            TotalMarks = r.TotalMarks,
            ObtainedMarks = r.ObtainedMarks,
            Percentage = r.Percentage,
            Status = r.Status,
            IsPublished = r.IsPublished
        }).ToList();

        return new PagedList<ResultListItem>(items, page, pageSize);
    }

    public async Task<bool> SetPublishedAsync(int resultId, bool published)
    {
        var result = await _db.Results.FindAsync(resultId);
        if (result is null)
        {
            return false;
        }

        result.IsPublished = published;
        await _db.SaveChangesAsync();
        await _leaderboard.RebuildForExamAsync(result.ExamId);

        return true;
    }
}
