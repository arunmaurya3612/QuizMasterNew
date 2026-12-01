using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuizMaster.Data;
using QuizMaster.Models;
using QuizMaster.ViewModels;

namespace QuizMaster.Controllers;

[Authorize(Roles = "Admin")]
public class ExaminationController : Controller
{
    private readonly ApplicationDbContext _db;

    public ExaminationController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? search, int? classGroupId, ExamStatus? status, int page = 1)
    {
        var query = _db.Examinations
            .AsNoTracking()
            .Include(exam => exam.ClassGroup)
            .Include(exam => exam.Subject)
            .AsQueryable();

        if (classGroupId.HasValue)
        {
            query = query.Where(exam => exam.ClassGroupId == classGroupId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(exam => exam.Status == status.Value);
        }

        var rows = await query.OrderByDescending(exam => exam.StartAt).ToListAsync();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            rows = rows.Where(exam => exam.Name.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        var attemptCounts = await _db.ExamAttempts
            .AsNoTracking()
            .GroupBy(attempt => attempt.ExamId)
            .Select(group => new { ExamId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.ExamId, item => item.Count);

        var now = DateTime.UtcNow;
        var items = rows.Select(exam => new ExaminationListItem
        {
            Id = exam.Id,
            Name = exam.Name,
            ClassGroupName = exam.ClassGroup?.Name ?? "-",
            SubjectName = exam.SubjectId is null ? "All Subjects" : exam.Subject?.Name ?? "-",
            ExamType = exam.ExamType,
            TotalQuestions = exam.TotalQuestions,
            TotalMarks = exam.TotalMarks,
            DurationMinutes = exam.DurationMinutes,
            StartAt = exam.StartAt,
            EndAt = exam.EndAt,
            Status = exam.Status,
            AttemptCount = attemptCounts.TryGetValue(exam.Id, out var count) ? count : 0,
            IsLive = now >= exam.StartAt && now <= exam.EndAt,
            IsPublished = exam.IsPublished
        }).ToList();

        await LoadLookupsAsync();
        ViewBag.Search = search;
        ViewBag.ClassGroupId = classGroupId;
        ViewBag.Status = status;

        return View(new PagedList<ExaminationListItem>(items, page, 10));
    }

    public async Task<IActionResult> Details(int id)
    {
        var exam = await _db.Examinations
            .AsNoTracking()
            .Include(item => item.ClassGroup)
            .Include(item => item.Subject)
            .Include(item => item.ExamQuestions)
                .ThenInclude(link => link.Question)
                    .ThenInclude(question => question!.Subject)
            .Include(item => item.CompetitionSchedules)
            .FirstOrDefaultAsync(item => item.Id == id);

        if (exam is null)
        {
            return NotFound();
        }

        ViewBag.AttemptCount = await _db.ExamAttempts.CountAsync(attempt => attempt.ExamId == id);
        return View(exam);
    }

    public async Task<IActionResult> Create()
    {
        await LoadLookupsAsync();
        var model = new ExaminationViewModel();
        await LoadQuestionSelectionsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ExaminationViewModel model)
    {
        await LoadLookupsAsync();
        await LoadQuestionSelectionsAsync(model);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (!await ValidateModelAsync(model))
        {
            return View(model);
        }

        var selectedQuestions = await ResolveSelectedQuestionsAsync(model);
        if (selectedQuestions is null)
        {
            return View(model);
        }

        model.TotalQuestions = selectedQuestions.Count;
        model.TotalMarks = selectedQuestions.Count * model.MarksPerQuestion;

        var exam = MapToExam(model, selectedQuestions);
        _db.Examinations.Add(exam);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Examination created with " + exam.ExamQuestions.Count + " manually selected questions.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var exam = await _db.Examinations.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id);
        if (exam is null)
        {
            return NotFound();
        }

        await LoadLookupsAsync();

        var selectedIds = await _db.ExamQuestions
            .AsNoTracking()
            .Where(link => link.ExamId == exam.Id)
            .OrderBy(link => link.DisplayOrder)
            .Select(link => link.QuestionId)
            .ToListAsync();

        var model = new ExaminationViewModel
        {
            Id = exam.Id,
            Name = exam.Name,
            ClassGroupId = exam.ClassGroupId,
            SubjectId = exam.SubjectId,
            ExamType = exam.ExamType,
            TotalQuestions = exam.TotalQuestions,
            TotalMarks = exam.TotalMarks,
            MarksPerQuestion = exam.MarksPerQuestion,
            NegativeMarks = exam.NegativeMarks,
            DurationMinutes = exam.DurationMinutes,
            StartAt = exam.StartAt,
            EndAt = exam.EndAt,
            PassingPercentage = exam.PassingPercentage,
            Status = exam.Status,
            ShuffleQuestions = exam.ShuffleQuestions,
            ShuffleOptions = exam.ShuffleOptions,
            ShowAnswerReview = exam.ShowAnswerReview,
            IsPublished = exam.IsPublished,
            SelectedQuestionIds = selectedIds
        };

        await LoadQuestionSelectionsAsync(model);
        ViewBag.HasAttempts = await _db.ExamAttempts.AnyAsync(attempt => attempt.ExamId == exam.Id);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ExaminationViewModel model)
    {
        await LoadLookupsAsync();
        await LoadQuestionSelectionsAsync(model);

        var exam = await _db.Examinations
            .Include(item => item.ExamQuestions)
            .FirstOrDefaultAsync(item => item.Id == model.Id);

        if (exam is null)
        {
            return NotFound();
        }

        var hasAttempts = await _db.ExamAttempts.AnyAsync(attempt => attempt.ExamId == exam.Id);
        ViewBag.HasAttempts = hasAttempts;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (!await ValidateModelAsync(model))
        {
            return View(model);
        }

        if (hasAttempts && (exam.ClassGroupId != model.ClassGroupId || exam.SubjectId != model.SubjectId))
        {
            ModelState.AddModelError(string.Empty,
                "Class group and subject cannot be changed because this exam already has attempts.");
            return View(model);
        }

        List<Question> selectedQuestions;
        if (hasAttempts)
        {
            var existingIds = exam.ExamQuestions
                .OrderBy(link => link.DisplayOrder)
                .Select(link => link.QuestionId)
                .ToList();

            model.SelectedQuestionIds = existingIds;
            selectedQuestions = await _db.Questions
                .AsNoTracking()
                .Where(question => existingIds.Contains(question.Id))
                .ToListAsync();
            selectedQuestions = existingIds
                .Select(id => selectedQuestions.First(question => question.Id == id))
                .ToList();
        }
        else
        {
            var resolved = await ResolveSelectedQuestionsAsync(model);
            if (resolved is null)
            {
                return View(model);
            }

            selectedQuestions = resolved;
            exam.ExamQuestions.Clear();
            for (var index = 0; index < selectedQuestions.Count; index++)
            {
                exam.ExamQuestions.Add(new ExamQuestion
                {
                    QuestionId = selectedQuestions[index].Id,
                    Marks = model.MarksPerQuestion,
                    DisplayOrder = index + 1
                });
            }
        }

        model.TotalQuestions = selectedQuestions.Count;
        model.TotalMarks = selectedQuestions.Count * model.MarksPerQuestion;

        exam.Name = model.Name;
        exam.ClassGroupId = model.ClassGroupId;
        exam.SubjectId = model.SubjectId;
        exam.ExamType = model.ExamType;
        exam.TotalQuestions = selectedQuestions.Count;
        exam.TotalMarks = model.TotalMarks;
        exam.MarksPerQuestion = model.MarksPerQuestion;
        exam.NegativeMarks = model.NegativeMarks;
        exam.DurationMinutes = model.DurationMinutes;
        exam.StartAt = model.StartAt;
        exam.EndAt = model.EndAt;
        exam.PassingPercentage = model.PassingPercentage;
        exam.Status = model.Status;
        exam.ShuffleQuestions = model.ShuffleQuestions;
        exam.ShuffleOptions = model.ShuffleOptions;
        exam.ShowAnswerReview = model.ShowAnswerReview;
        exam.IsPublished = model.IsPublished;
        exam.ModifiedDate = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        TempData["Success"] = hasAttempts
            ? "Examination updated. Question selection was locked because attempts already exist."
            : "Examination updated with manually selected questions.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var exam = await _db.Examinations.FindAsync(id);
        if (exam is null)
        {
            return NotFound();
        }

        if (await _db.ExamAttempts.AnyAsync(attempt => attempt.ExamId == id))
        {
            TempData["Error"] = "This exam has attempts and cannot be deleted.";
            return RedirectToAction(nameof(Index));
        }

        _db.Examinations.Remove(exam);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Examination deleted.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TogglePublish(int id)
    {
        var exam = await _db.Examinations.FindAsync(id);
        if (exam is null)
        {
            return NotFound();
        }

        exam.IsPublished = !exam.IsPublished;
        exam.ModifiedDate = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        TempData["Success"] = exam.IsPublished ? "Exam published." : "Exam unpublished.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Schedules()
    {
        var schedules = await _db.CompetitionSchedules
            .AsNoTracking()
            .Include(schedule => schedule.Examination)
            .OrderByDescending(schedule => schedule.StartAt)
            .Select(schedule => new ScheduleViewModel
            {
                Id = schedule.Id,
                ExaminationId = schedule.ExaminationId,
                ExamName = schedule.Examination!.Name,
                Title = schedule.Title,
                Description = schedule.Description,
                StartAt = schedule.StartAt,
                EndAt = schedule.EndAt,
                IsActive = schedule.IsActive
            })
            .ToListAsync();

        return View(schedules);
    }

    public async Task<IActionResult> CreateSchedule()
    {
        await LoadExaminationsAsync();
        return View(new ScheduleViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateSchedule(ScheduleViewModel model)
    {
        await LoadExaminationsAsync();

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (model.EndAt <= model.StartAt)
        {
            ModelState.AddModelError(nameof(model.EndAt), "End time must be after start time.");
            return View(model);
        }

        _db.CompetitionSchedules.Add(new CompetitionSchedule
        {
            ExaminationId = model.ExaminationId,
            Title = model.Title,
            Description = model.Description,
            StartAt = model.StartAt,
            EndAt = model.EndAt,
            IsActive = model.IsActive,
            CreatedDate = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = "Competition schedule created.";
        return RedirectToAction(nameof(Schedules));
    }

    public async Task<IActionResult> EditSchedule(int id)
    {
        var schedule = await _db.CompetitionSchedules.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id);
        if (schedule is null)
        {
            return NotFound();
        }

        await LoadExaminationsAsync();
        return View(new ScheduleViewModel
        {
            Id = schedule.Id,
            ExaminationId = schedule.ExaminationId,
            Title = schedule.Title,
            Description = schedule.Description,
            StartAt = schedule.StartAt,
            EndAt = schedule.EndAt,
            IsActive = schedule.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditSchedule(ScheduleViewModel model)
    {
        await LoadExaminationsAsync();

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (model.EndAt <= model.StartAt)
        {
            ModelState.AddModelError(nameof(model.EndAt), "End time must be after start time.");
            return View(model);
        }

        var schedule = await _db.CompetitionSchedules.FindAsync(model.Id);
        if (schedule is null)
        {
            return NotFound();
        }

        schedule.ExaminationId = model.ExaminationId;
        schedule.Title = model.Title;
        schedule.Description = model.Description;
        schedule.StartAt = model.StartAt;
        schedule.EndAt = model.EndAt;
        schedule.IsActive = model.IsActive;
        schedule.ModifiedDate = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        TempData["Success"] = "Competition schedule updated.";

        return RedirectToAction(nameof(Schedules));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSchedule(int id)
    {
        var schedule = await _db.CompetitionSchedules.FindAsync(id);
        if (schedule is null)
        {
            return NotFound();
        }

        _db.CompetitionSchedules.Remove(schedule);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Competition schedule deleted.";

        return RedirectToAction(nameof(Schedules));
    }

    private async Task<bool> ValidateModelAsync(ExaminationViewModel model)
    {
        if (model.EndAt <= model.StartAt)
        {
            ModelState.AddModelError(nameof(model.EndAt), "End time must be after start time.");
            return false;
        }

        if (!await _db.ClassGroups.AnyAsync(group => group.Id == model.ClassGroupId && group.IsActive))
        {
            ModelState.AddModelError(nameof(model.ClassGroupId), "Please select a valid class group.");
            return false;
        }

        if (model.ExamType == ExamType.SubjectWise)
        {
            if (!model.SubjectId.HasValue ||
                !await _db.Subjects.AnyAsync(subject =>
                    subject.Id == model.SubjectId.Value && subject.ClassGroupId == model.ClassGroupId))
            {
                ModelState.AddModelError(nameof(model.SubjectId), "Select a valid subject for this class group.");
                return false;
            }
        }
        else
        {
            model.SubjectId = null;
        }

        return true;
    }

    private async Task<List<ExamQuestionSelection>> LoadQuestionSelectionsAsync(ExaminationViewModel model)
    {
        model.AvailableQuestions = await _db.Questions
            .AsNoTracking()
            .Where(question => question.Status == QuestionStatus.Active)
            .OrderBy(question => question.ClassGroup!.DisplayOrder)
            .ThenBy(question => question.Subject!.Name)
            .ThenBy(question => question.Id)
            .Select(question => new ExamQuestionSelection
            {
                Id = question.Id,
                Title = question.Title,
                ClassGroupId = question.ClassGroupId,
                ClassGroupName = question.ClassGroup!.Name,
                SubjectId = question.SubjectId,
                SubjectName = question.Subject!.Name,
                DifficultyLevel = question.DifficultyLevel
            })
            .ToListAsync();

        return model.AvailableQuestions;
    }

    private async Task<List<Question>?> ResolveSelectedQuestionsAsync(ExaminationViewModel model)
    {
        var ids = model.SelectedQuestionIds
            .Where(id => id > 0)
            .Distinct()
            .ToList();

        if (ids.Count == 0)
        {
            ModelState.AddModelError(nameof(model.SelectedQuestionIds), "Select at least one question for this exam.");
            return null;
        }

        var query = _db.Questions
            .AsNoTracking()
            .Where(question =>
                ids.Contains(question.Id) &&
                question.Status == QuestionStatus.Active &&
                question.ClassGroupId == model.ClassGroupId);

        if (model.SubjectId.HasValue)
        {
            query = query.Where(question => question.SubjectId == model.SubjectId.Value);
        }

        var questions = await query.ToListAsync();
        if (questions.Count != ids.Count)
        {
            ModelState.AddModelError(nameof(model.SelectedQuestionIds),
                "One or more selected questions are invalid for this class group or subject.");
            return null;
        }

        return ids.Select(id => questions.First(question => question.Id == id)).ToList();
    }

    private static Examination MapToExam(ExaminationViewModel model, List<Question> selectedQuestions)
    {
        var now = DateTime.UtcNow;
        var status = model.Status == ExamStatus.Cancelled
            ? ExamStatus.Cancelled
            : now < model.StartAt
                ? ExamStatus.Scheduled
                : now > model.EndAt
                    ? ExamStatus.Completed
                    : ExamStatus.Live;

        var exam = new Examination
        {
            Name = model.Name,
            ClassGroupId = model.ClassGroupId,
            SubjectId = model.SubjectId,
            ExamType = model.ExamType,
            TotalQuestions = selectedQuestions.Count,
            TotalMarks = selectedQuestions.Count * model.MarksPerQuestion,
            MarksPerQuestion = model.MarksPerQuestion,
            NegativeMarks = model.NegativeMarks,
            DurationMinutes = model.DurationMinutes,
            StartAt = model.StartAt,
            EndAt = model.EndAt,
            PassingPercentage = model.PassingPercentage,
            Status = status,
            ShuffleQuestions = model.ShuffleQuestions,
            ShuffleOptions = model.ShuffleOptions,
            ShowAnswerReview = model.ShowAnswerReview,
            IsPublished = model.IsPublished,
            CreatedDate = now
        };

        for (var index = 0; index < selectedQuestions.Count; index++)
        {
            exam.ExamQuestions.Add(new ExamQuestion
            {
                QuestionId = selectedQuestions[index].Id,
                Marks = model.MarksPerQuestion,
                DisplayOrder = index + 1
            });
        }

        return exam;
    }

    private async Task LoadLookupsAsync()
    {
        ViewBag.ClassGroups = await _db.ClassGroups
            .Where(group => group.IsActive)
            .OrderBy(group => group.DisplayOrder)
            .ToListAsync();

        ViewBag.Subjects = await _db.Subjects
            .AsNoTracking()
            .Where(subject => subject.IsActive)
            .OrderBy(subject => subject.Name)
            .ToListAsync();
    }

    private async Task LoadExaminationsAsync()
    {
        ViewBag.Examinations = await _db.Examinations
            .AsNoTracking()
            .OrderBy(exam => exam.Name)
            .Select(exam => new { exam.Id, exam.Name })
            .ToListAsync();
    }
}
