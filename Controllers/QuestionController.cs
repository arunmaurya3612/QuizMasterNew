using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuizMaster.Data;
using QuizMaster.Models;
using QuizMaster.Services;
using QuizMaster.ViewModels;

namespace QuizMaster.Controllers;

[Authorize(Roles = "Admin")]
public class QuestionController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IQuestionImportService _importer;

    public QuestionController(ApplicationDbContext db, IQuestionImportService importer)
    {
        _db = db;
        _importer = importer;
    }

    public async Task<IActionResult> Index(QuestionFilterViewModel filter)
    {
        filter ??= new QuestionFilterViewModel();

        var query = _db.Questions
            .AsNoTracking()
            .Include(question => question.ClassGroup)
            .Include(question => question.Subject)
            .Include(question => question.Options)
            .AsQueryable();

        if (filter.ClassGroupId.HasValue)
        {
            query = query.Where(question => question.ClassGroupId == filter.ClassGroupId.Value);
        }

        if (filter.SubjectId.HasValue)
        {
            query = query.Where(question => question.SubjectId == filter.SubjectId.Value);
        }

        if (filter.DifficultyLevel.HasValue)
        {
            query = query.Where(question => question.DifficultyLevel == filter.DifficultyLevel.Value);
        }

        if (filter.Status.HasValue)
        {
            query = query.Where(question => question.Status == filter.Status.Value);
        }

        var rows = await query
            .OrderByDescending(question => question.CreatedDate)
            .ToListAsync();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            rows = rows.Where(question =>
                question.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                question.Subject!.Name.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        var items = rows.Select(question => new QuestionListItem
        {
            Id = question.Id,
            Title = question.Title,
            ClassGroupName = question.ClassGroup?.Name ?? "-",
            SubjectName = question.Subject?.Name ?? "-",
            DifficultyLevel = question.DifficultyLevel,
            Status = question.Status,
            CorrectOptionText = question.Options
                .OrderBy(option => option.OptionOrder)
                .FirstOrDefault(option => option.IsCorrect)?.OptionText ?? "-",
            CreatedDate = question.CreatedDate
        }).ToList();

        await LoadLookupsAsync(filter.ClassGroupId);
        ViewBag.Filter = filter;
        return View(new PagedList<QuestionListItem>(items, filter.Page, 10));
    }

    public async Task<IActionResult> Create()
    {
        await LoadLookupsAsync();
        return View(new QuestionViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(QuestionViewModel model)
    {
        await LoadLookupsAsync(model.ClassGroupId);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (!await _db.Subjects.AnyAsync(subject =>
                subject.Id == model.SubjectId && subject.ClassGroupId == model.ClassGroupId))
        {
            ModelState.AddModelError(nameof(model.SubjectId), "Select a subject that belongs to the chosen class group.");
            return View(model);
        }

        var question = new Question
        {
            Title = model.Title,
            ClassGroupId = model.ClassGroupId,
            SubjectId = model.SubjectId,
            DifficultyLevel = model.DifficultyLevel,
            Status = model.Status,
            Explanation = model.Explanation,
            CreatedBy = User.Identity?.Name,
            CreatedDate = DateTime.UtcNow
        };

        question.Options.Add(CreateOption(model.OptionA, 1, model.CorrectOption));
        question.Options.Add(CreateOption(model.OptionB, 2, model.CorrectOption));
        question.Options.Add(CreateOption(model.OptionC, 3, model.CorrectOption));
        question.Options.Add(CreateOption(model.OptionD, 4, model.CorrectOption));

        _db.Questions.Add(question);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Question created.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var question = await _db.Questions
            .AsNoTracking()
            .Include(item => item.Options)
            .FirstOrDefaultAsync(item => item.Id == id);

        if (question is null)
        {
            return NotFound();
        }

        await LoadLookupsAsync(question.ClassGroupId);

        var options = question.Options.OrderBy(option => option.OptionOrder).ToList();
        var correct = options.FirstOrDefault(option => option.IsCorrect);

        return View(new QuestionViewModel
        {
            Id = question.Id,
            Title = question.Title,
            ClassGroupId = question.ClassGroupId,
            SubjectId = question.SubjectId,
            DifficultyLevel = question.DifficultyLevel,
            Status = question.Status,
            Explanation = question.Explanation,
            OptionA = OptionText(options, 1),
            OptionB = OptionText(options, 2),
            OptionC = OptionText(options, 3),
            OptionD = OptionText(options, 4),
            CorrectOption = correct?.OptionOrder ?? 1
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(QuestionViewModel model)
    {
        await LoadLookupsAsync(model.ClassGroupId);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var question = await _db.Questions
            .Include(item => item.Options)
            .FirstOrDefaultAsync(item => item.Id == model.Id);

        if (question is null)
        {
            return NotFound();
        }

        if (!await _db.Subjects.AnyAsync(subject =>
                subject.Id == model.SubjectId && subject.ClassGroupId == model.ClassGroupId))
        {
            ModelState.AddModelError(nameof(model.SubjectId), "Select a subject that belongs to the chosen class group.");
            return View(model);
        }

        question.Title = model.Title;
        question.ClassGroupId = model.ClassGroupId;
        question.SubjectId = model.SubjectId;
        question.DifficultyLevel = model.DifficultyLevel;
        question.Status = model.Status;
        question.Explanation = model.Explanation;
        question.ModifiedDate = DateTime.UtcNow;

        var texts = new[] { model.OptionA, model.OptionB, model.OptionC, model.OptionD };
        var existing = question.Options.OrderBy(option => option.OptionOrder).ToList();

        for (var index = 0; index < 4; index++)
        {
            var order = index + 1;
            var option = existing.FirstOrDefault(item => item.OptionOrder == order);

            if (option is null)
            {
                option = new QuestionOption { OptionOrder = order, CreatedDate = DateTime.UtcNow };
                question.Options.Add(option);
            }

            option.OptionText = texts[index];
            option.IsCorrect = model.CorrectOption == order;
            option.ModifiedDate = DateTime.UtcNow;
        }

        foreach (var extra in existing.Where(item => item.OptionOrder > 4).ToList())
        {
            question.Options.Remove(extra);
        }

        await _db.SaveChangesAsync();
        TempData["Success"] = "Question updated.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var question = await _db.Questions.FindAsync(id);
        if (question is null)
        {
            return NotFound();
        }

        var inUse =
            await _db.ExamQuestions.AnyAsync(item => item.QuestionId == id) ||
            await _db.StudentAnswers.AnyAsync(answer => answer.QuestionId == id);

        if (inUse)
        {
            TempData["Error"] = "This question is used by an exam or attempt and cannot be deleted.";
            return RedirectToAction(nameof(Index));
        }

        _db.Questions.Remove(question);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Question deleted.";

        return RedirectToAction(nameof(Index));
    }

    public IActionResult Import()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Import(IFormFile file)
    {
        if (file is null || file.Length == 0)
        {
            ModelState.AddModelError(nameof(file), "Please choose an Excel file.");
            return View();
        }

        var extension = Path.GetExtension(file.FileName);
        if (!extension.Equals(".xlsx", StringComparison.OrdinalIgnoreCase) &&
            !extension.Equals(".xlsm", StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(nameof(file), "Only .xlsx and .xlsm files are supported.");
            return View();
        }

        using var stream = file.OpenReadStream();
        var result = await _importer.ImportAsync(stream, User.Identity?.Name ?? "Admin");

        if (result.Imported > 0)
        {
            TempData["Success"] = $"{result.Imported} question(s) imported.";
        }

        if (result.Errors.Count > 0)
        {
            TempData["ImportErrors"] = string.Join(" | ", result.Errors.Take(20));
        }

        return RedirectToAction(nameof(Index));
    }

    public IActionResult DownloadTemplate()
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Questions");

        var headers = new[]
        {
            "Class Group", "Subject", "Question", "Option A", "Option B", "Option C", "Option D",
            "Correct Option", "Difficulty", "Explanation"
        };

        for (var index = 0; index < headers.Length; index++)
        {
            sheet.Cell(1, index + 1).Value = headers[index];
        }

        sheet.Cell(2, 1).Value = "Class 6 to 8";
        sheet.Cell(2, 2).Value = "Mathematics";
        sheet.Cell(2, 3).Value = "What is 5 + 3?";
        sheet.Cell(2, 4).Value = "7";
        sheet.Cell(2, 5).Value = "8";
        sheet.Cell(2, 6).Value = "9";
        sheet.Cell(2, 7).Value = "10";
        sheet.Cell(2, 8).Value = "B";
        sheet.Cell(2, 9).Value = "Easy";
        sheet.Cell(2, 10).Value = "5 plus 3 equals 8.";

        for (var column = 1; column <= headers.Length; column++)
        {
            sheet.Column(column).Width = 22;
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        return File(
            stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "QuestionImportTemplate.xlsx");
    }

    private static QuestionOption CreateOption(string text, int order, int correctOption) => new()
    {
        OptionText = text,
        OptionOrder = order,
        IsCorrect = order == correctOption,
        CreatedDate = DateTime.UtcNow
    };

    private static string OptionText(List<QuestionOption> options, int order) =>
        options.FirstOrDefault(option => option.OptionOrder == order)?.OptionText ?? string.Empty;

    private async Task LoadLookupsAsync(int? classGroupId = null)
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
}
