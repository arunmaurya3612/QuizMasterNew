using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuizMaster.Data;
using QuizMaster.Services;

namespace QuizMaster.Controllers;

[Authorize]
public class ResultController : Controller
{
    private readonly IResultService _results;
    private readonly ApplicationDbContext _db;

    public ResultController(IResultService results, ApplicationDbContext db)
    {
        _results = results;
        _db = db;
    }

    public IActionResult Index()
    {
        return IsAdmin
            ? RedirectToAction(nameof(AdminList))
            : RedirectToAction(nameof(History));
    }

    public async Task<IActionResult> Details(int id)
    {
        var model = await _results.GetResultAsync(id, IsAdmin ? null : StudentId, IsAdmin);
        if (model is null)
        {
            return Forbid();
        }

        return View(model);
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> AdminList(string? search, int? classGroupId, int page = 1)
    {
        ViewBag.ClassGroups = await _db.ClassGroups.OrderBy(group => group.DisplayOrder).ToListAsync();
        ViewBag.Search = search;
        ViewBag.ClassGroupId = classGroupId;

        return View(await _results.GetResultsAsync(search, classGroupId, page, 10));
    }

    [Authorize(Roles = "Student")]
    public async Task<IActionResult> History(int page = 1)
    {
        return View(await _results.GetResultsAsync(null, null, page, 10, StudentId));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> TogglePublish(int id)
    {
        var result = await _db.Results.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id);
        if (result is null)
        {
            return NotFound();
        }

        await _results.SetPublishedAsync(id, !result.IsPublished);
        TempData["Success"] = result.IsPublished ? "Result unpublished." : "Result published.";

        return RedirectToAction(nameof(AdminList));
    }

    private bool IsAdmin => User.IsInRole("Admin");

    private string StudentId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
}
