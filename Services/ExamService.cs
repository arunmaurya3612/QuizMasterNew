using Microsoft.EntityFrameworkCore;
using QuizMaster.Data;
using QuizMaster.Models;
using QuizMaster.ViewModels;

namespace QuizMaster.Services;

public class ExamService : IExamService
{
    private readonly ApplicationDbContext _db;
    private readonly IResultService _results;

    public ExamService(ApplicationDbContext db, IResultService results)
    {
        _db = db;
        _results = results;
    }

    public async Task<List<AvailableExamViewModel>> GetAvailableExamsAsync(string studentId, int? classGroupId)
    {
        var now = DateTime.UtcNow;

        var attempts = await _db.ExamAttempts
            .AsNoTracking()
            .Where(a => a.StudentId == studentId)
            .ToDictionaryAsync(a => a.ExamId);

        var questionCounts = await _db.ExamQuestions
            .AsNoTracking()
            .GroupBy(x => x.ExamId)
            .Select(g => new { ExamId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.ExamId, x => x.Count);

        var resultIds = await _db.Results
            .AsNoTracking()
            .Where(r => r.StudentId == studentId)
            .ToDictionaryAsync(r => r.AttemptId, r => r.Id);

        var exams = await _db.Examinations
            .AsNoTracking()
            .Include(e => e.ClassGroup)
            .Include(e => e.Subject)
            .Where(e =>
                e.IsPublished &&
                e.Status != ExamStatus.Cancelled &&
                (!classGroupId.HasValue || e.ClassGroupId == classGroupId.Value))
            .OrderBy(e => e.StartAt)
            .ToListAsync();

        var list = new List<AvailableExamViewModel>();

        foreach (var exam in exams)
        {
            attempts.TryGetValue(exam.Id, out var attempt);
            questionCounts.TryGetValue(exam.Id, out var questionCount);
            var hasQuestions = questionCount > 0;
            var inWindow = now >= exam.StartAt && now <= exam.EndAt;
            var canStart = hasQuestions && inWindow && attempt is null;

            var message = attempt is not null
                ? attempt.Status == AttemptStatus.InProgress ? "Attempt in progress" : "Already attempted"
                : now < exam.StartAt ? "Not started yet"
                : now > exam.EndAt ? "Exam closed"
                : !hasQuestions ? "Questions not configured"
                : "Ready to start";

            list.Add(new AvailableExamViewModel
            {
                ExamId = exam.Id,
                ClassGroupId = exam.ClassGroupId,
                SubjectId = exam.SubjectId,
                ExamName = exam.Name,
                ClassGroupName = exam.ClassGroup?.Name ?? "-",
                SubjectName = exam.SubjectId is null ? "All Subjects" : exam.Subject?.Name ?? "-",
                ExamType = exam.ExamType,
                TotalQuestions = exam.TotalQuestions,
                TotalMarks = exam.TotalMarks,
                DurationMinutes = exam.DurationMinutes,
                StartAt = exam.StartAt,
                EndAt = exam.EndAt,
                AttemptStatus = attempt?.Status,
                ResultId = attempt is not null && resultIds.TryGetValue(attempt.Id, out var resultId) ? resultId : null,
                CanStart = canStart,
                StatusMessage = message
            });
        }

        return list;
    }

    public async Task<int?> GetExistingAttemptIdAsync(int examId, string studentId)
    {
        var attempt = await _db.ExamAttempts
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.ExamId == examId && a.StudentId == studentId);

        return attempt?.Id;
    }

    public async Task<ExamAttempt?> StartAttemptAsync(int examId, string studentId)
    {
        var now = DateTime.UtcNow;

        var exam = await _db.Examinations
            .Include(e => e.ExamQuestions)
            .FirstOrDefaultAsync(e => e.Id == examId);

        if (exam is null ||
            !exam.IsPublished ||
            exam.Status == ExamStatus.Cancelled ||
            now < exam.StartAt ||
            now > exam.EndAt ||
            exam.ExamQuestions.Count == 0)
        {
            return null;
        }

        var alreadyAttempted = await _db.ExamAttempts
            .AnyAsync(a => a.ExamId == examId && a.StudentId == studentId);

        if (alreadyAttempted)
        {
            return null;
        }

        var attempt = new ExamAttempt
        {
            ExamId = examId,
            StudentId = studentId,
            StartedAt = now,
            Status = AttemptStatus.InProgress,
            CreatedDate = now
        };

        foreach (var examQuestion in exam.ExamQuestions.OrderBy(x => x.DisplayOrder))
        {
            attempt.StudentAnswers.Add(new StudentAnswer
            {
                QuestionId = examQuestion.QuestionId,
                DisplayOrder = examQuestion.DisplayOrder
            });
        }

        _db.ExamAttempts.Add(attempt);
        await _db.SaveChangesAsync();

        return attempt;
    }

    public async Task<TakeExamViewModel?> GetTakeExamAsync(int attemptId, string studentId)
    {
        var attempt = await _db.ExamAttempts
            .AsNoTracking()
            .Include(a => a.Exam)
            .FirstOrDefaultAsync(a => a.Id == attemptId && a.StudentId == studentId);

        if (attempt is null || attempt.Status != AttemptStatus.InProgress)
        {
            return null;
        }

        var exam = attempt.Exam!;
        var answers = await _db.StudentAnswers
            .AsNoTracking()
            .Where(a => a.AttemptId == attemptId)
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
            .OrderBy(o => o.OptionOrder)
            .ToListAsync();

        var marks = await _db.ExamQuestions
            .AsNoTracking()
            .Where(x => x.ExamId == attempt.ExamId && questionIds.Contains(x.QuestionId))
            .ToDictionaryAsync(x => x.QuestionId, x => x.Marks);

        var questionMap = questions.ToDictionary(q => q.Id);
        var model = new TakeExamViewModel
        {
            AttemptId = attempt.Id,
            ExamId = attempt.ExamId,
            ExamName = exam.Name,
            StartedAt = attempt.StartedAt,
            EndsAt = GetDeadline(attempt, exam),
            DurationMinutes = exam.DurationMinutes,
            ShuffleOptions = exam.ShuffleOptions
        };

        var number = 0;
        foreach (var answer in answers)
        {
            if (!questionMap.TryGetValue(answer.QuestionId, out var question))
            {
                continue;
            }

            number++;
            var questionOptions = options
                .Where(o => o.QuestionId == question.Id)
                .OrderBy(o => o.OptionOrder)
                .ToList();

            if (exam.ShuffleOptions)
            {
                questionOptions = StableShuffle(questionOptions, attemptId * 100000 + question.Id);
            }

            model.Questions.Add(new TakeExamQuestion
            {
                QuestionId = question.Id,
                Number = number,
                Title = question.Title,
                Marks = marks.TryGetValue(question.Id, out var mark) ? mark : exam.MarksPerQuestion,
                SelectedOptionId = answer.SelectedOptionId,
                MarkedForReview = answer.MarkedForReview,
                Options = questionOptions.Select(o => new TakeExamOption
                {
                    OptionId = o.Id,
                    Text = o.OptionText,
                    Order = o.OptionOrder
                }).ToList()
            });
        }

        return model;
    }

    public async Task<bool> SaveAnswerAsync(SaveAnswerRequest request, string studentId)
    {
        var attempt = await _db.ExamAttempts
            .AsNoTracking()
            .Include(a => a.Exam)
            .FirstOrDefaultAsync(a => a.Id == request.AttemptId && a.StudentId == studentId);

        if (attempt is null || attempt.Status != AttemptStatus.InProgress)
        {
            return false;
        }

        if (DateTime.UtcNow > GetDeadline(attempt, attempt.Exam!))
        {
            return false;
        }

        if (request.OptionId.HasValue)
        {
            var validOption = await _db.QuestionOptions
                .AnyAsync(o => o.Id == request.OptionId.Value && o.QuestionId == request.QuestionId);

            if (!validOption)
            {
                return false;
            }
        }

        var answer = await _db.StudentAnswers
            .FirstOrDefaultAsync(a => a.AttemptId == request.AttemptId && a.QuestionId == request.QuestionId);

        if (answer is null)
        {
            return false;
        }

        answer.SelectedOptionId = request.OptionId;
        answer.MarkedForReview = request.MarkedForReview;
        answer.AnsweredAt = request.OptionId.HasValue ? DateTime.UtcNow : null;
        answer.ModifiedDate = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<(int AttemptId, int ResultId)?> SubmitAsync(int attemptId, string studentId, bool autoSubmitted)
    {
        var attempt = await _db.ExamAttempts
            .Include(a => a.Exam)
            .FirstOrDefaultAsync(a => a.Id == attemptId && a.StudentId == studentId);

        if (attempt is null)
        {
            return null;
        }

        if (attempt.Status != AttemptStatus.InProgress)
        {
            var existing = await _db.Results
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.AttemptId == attemptId);

            return existing is null ? null : (attemptId, existing.Id);
        }

        var wasForced = autoSubmitted || DateTime.UtcNow > GetDeadline(attempt, attempt.Exam!);
        var resultId = await _results.CalculateAndPersistAsync(attemptId, wasForced);

        return (attemptId, resultId);
    }

    public async Task<int> GetRemainingSecondsAsync(int attemptId, string studentId)
    {
        var attempt = await _db.ExamAttempts
            .AsNoTracking()
            .Include(a => a.Exam)
            .FirstOrDefaultAsync(a => a.Id == attemptId && a.StudentId == studentId);

        if (attempt is null || attempt.Status != AttemptStatus.InProgress)
        {
            return 0;
        }

        var deadline = GetDeadline(attempt, attempt.Exam!);
        var remaining = (deadline - DateTime.UtcNow).TotalSeconds;

        return (int)Math.Clamp(remaining, 0, int.MaxValue);
    }

    private static DateTime GetDeadline(ExamAttempt attempt, Examination exam)
    {
        var attemptEnd = attempt.StartedAt.AddMinutes(exam.DurationMinutes);
        return attemptEnd < exam.EndAt ? attemptEnd : exam.EndAt;
    }

    private static List<T> StableShuffle<T>(List<T> source, int seed)
    {
        var result = source.ToList();
        var random = new Random(seed);

        for (var index = result.Count - 1; index > 0; index--)
        {
            var swapWith = random.Next(index + 1);
            (result[index], result[swapWith]) = (result[swapWith], result[index]);
        }

        return result;
    }
}
