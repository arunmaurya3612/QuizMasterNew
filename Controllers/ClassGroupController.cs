using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuizMaster.Data;
using QuizMaster.Models;
using QuizMaster.ViewModels;

namespace QuizMaster.Controllers;

[Authorize(Roles = "Admin")]
public class ClassGroupController : Controller
{
    private readonly ApplicationDbContext _db;

    public ClassGroupController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? search, int page = 1)
    {
        var query = _db.ClassGroups.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(group =>
                group.Name.Contains(term) || group.Code.Contains(term));
        }

        var items = await query
            .OrderBy(group => group.DisplayOrder)
            .Select(group => new ClassGroupViewModel
            {
                Id = group.Id,
                Name = group.Name,
                Code = group.Code,
                DisplayOrder = group.DisplayOrder,
                IsActive = group.IsActive
            })
            .ToListAsync();

        ViewBag.Search = search;
        return View(new PagedList<ClassGroupViewModel>(items, page, 10));
    }

    public async Task<IActionResult> Details(int id)
    {
        var group = await _db.ClassGroups
            .AsNoTracking()
            .Include(item => item.Subjects)
            .FirstOrDefaultAsync(item => item.Id == id);

        if (group is null)
        {
            return NotFound();
        }

        return View(group);
    }

    public IActionResult Create()
    {
        return View(new ClassGroupViewModel { IsActive = true, DisplayOrder = 1 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ClassGroupViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (await _db.ClassGroups.AnyAsync(group => group.Code == model.Code))
        {
            ModelState.AddModelError(nameof(model.Code), "This class code already exists.");
            return View(model);
        }

        _db.ClassGroups.Add(new ClassGroup
        {
            Name = model.Name,
            Code = model.Code,
            DisplayOrder = model.DisplayOrder,
            IsActive = model.IsActive,
            CreatedDate = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = "Class group created.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var group = await _db.ClassGroups.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id);
        if (group is null)
        {
            return NotFound();
        }

        return View(new ClassGroupViewModel
        {
            Id = group.Id,
            Name = group.Name,
            Code = group.Code,
            DisplayOrder = group.DisplayOrder,
            IsActive = group.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ClassGroupViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var group = await _db.ClassGroups.FirstOrDefaultAsync(item => item.Id == model.Id);
        if (group is null)
        {
            return NotFound();
        }

        if (await _db.ClassGroups.AnyAsync(item => item.Code == model.Code && item.Id != model.Id))
        {
            ModelState.AddModelError(nameof(model.Code), "This class code already exists.");
            return View(model);
        }

        group.Name = model.Name;
        group.Code = model.Code;
        group.DisplayOrder = model.DisplayOrder;
        group.IsActive = model.IsActive;
        group.ModifiedDate = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        TempData["Success"] = "Class group updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var group = await _db.ClassGroups.FindAsync(id);
        if (group is null)
        {
            return NotFound();
        }

        var hasChildren =
            await _db.Subjects.AnyAsync(item => item.ClassGroupId == id) ||
            await _db.Questions.AnyAsync(item => item.ClassGroupId == id) ||
            await _db.Examinations.AnyAsync(item => item.ClassGroupId == id) ||
            await _db.StudentProfiles.AnyAsync(item => item.ClassGroupId == id);

        if (hasChildren)
        {
            TempData["Error"] = "This class group is in use and cannot be deleted.";
            return RedirectToAction(nameof(Index));
        }

        _db.ClassGroups.Remove(group);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Class group deleted.";

        return RedirectToAction(nameof(Index));
    }
}
