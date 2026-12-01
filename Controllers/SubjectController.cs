using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuizMaster.Data;
using QuizMaster.Models;
using QuizMaster.ViewModels;

namespace QuizMaster.Controllers;

[Authorize(Roles = "Admin")]
public class SubjectController : Controller
{
    private readonly ApplicationDbContext _db;

    public SubjectController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(int? classGroupId, string? search, int page = 1)
    {
        var query = _db.Subjects
            .AsNoTracking()
            .Include(subject => subject.ClassGroup)
            .AsQueryable();

        if (classGroupId.HasValue)
        {
            query = query.Where(subject => subject.ClassGroupId == classGroupId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(subject =>
                subject.Name.Contains(term) || subject.Code.Contains(term));
        }

        var items = await query
            .OrderBy(subject => subject.ClassGroup!.DisplayOrder)
            .ThenBy(subject => subject.Name)
            .Select(subject => new SubjectViewModel
            {
                Id = subject.Id,
                Name = subject.Name,
                Code = subject.Code,
                ClassGroupId = subject.ClassGroupId,
                IsActive = subject.IsActive
            })
            .ToListAsync();

        await LoadClassGroupsAsync();
        ViewBag.ClassGroupId = classGroupId;
        ViewBag.Search = search;

        return View(new PagedList<SubjectViewModel>(items, page, 10));
    }

    public async Task<IActionResult> Create()
    {
        await LoadClassGroupsAsync();
        return View(new SubjectViewModel { IsActive = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SubjectViewModel model)
    {
        await LoadClassGroupsAsync();

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (!await _db.ClassGroups.AnyAsync(group => group.Id == model.ClassGroupId && group.IsActive))
        {
            ModelState.AddModelError(nameof(model.ClassGroupId), "Please select a valid class group.");
            return View(model);
        }

        if (await _db.Subjects.AnyAsync(subject =>
                subject.ClassGroupId == model.ClassGroupId && subject.Name == model.Name))
        {
            ModelState.AddModelError(nameof(model.Name), "This subject already exists for the selected class group.");
            return View(model);
        }

        _db.Subjects.Add(new Subject
        {
            Name = model.Name,
            Code = model.Code,
            ClassGroupId = model.ClassGroupId,
            IsActive = model.IsActive,
            CreatedDate = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = "Subject created.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var subject = await _db.Subjects.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id);
        if (subject is null)
        {
            return NotFound();
        }

        await LoadClassGroupsAsync();
        return View(new SubjectViewModel
        {
            Id = subject.Id,
            Name = subject.Name,
            Code = subject.Code,
            ClassGroupId = subject.ClassGroupId,
            IsActive = subject.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(SubjectViewModel model)
    {
        await LoadClassGroupsAsync();

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var subject = await _db.Subjects.FindAsync(model.Id);
        if (subject is null)
        {
            return NotFound();
        }

        if (await _db.Subjects.AnyAsync(item =>
                item.ClassGroupId == model.ClassGroupId &&
                item.Name == model.Name &&
                item.Id != model.Id))
        {
            ModelState.AddModelError(nameof(model.Name), "This subject already exists for the selected class group.");
            return View(model);
        }

        subject.Name = model.Name;
        subject.Code = model.Code;
        subject.ClassGroupId = model.ClassGroupId;
        subject.IsActive = model.IsActive;
        subject.ModifiedDate = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        TempData["Success"] = "Subject updated.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var subject = await _db.Subjects.FindAsync(id);
        if (subject is null)
        {
            return NotFound();
        }

        var inUse =
            await _db.Questions.AnyAsync(question => question.SubjectId == id) ||
            await _db.Examinations.AnyAsync(exam => exam.SubjectId == id);

        if (inUse)
        {
            TempData["Error"] = "This subject is in use and cannot be deleted.";
            return RedirectToAction(nameof(Index));
        }

        _db.Subjects.Remove(subject);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Subject deleted.";

        return RedirectToAction(nameof(Index));
    }

    private async Task LoadClassGroupsAsync()
    {
        ViewBag.ClassGroups = await _db.ClassGroups
            .Where(group => group.IsActive)
            .OrderBy(group => group.DisplayOrder)
            .ToListAsync();
    }
}
