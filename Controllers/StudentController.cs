using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuizMaster.Data;
using QuizMaster.Models;
using QuizMaster.Services;
using QuizMaster.ViewModels;

namespace QuizMaster.Controllers;

[Authorize(Roles = "Student")]
public class StudentController : Controller
{
    private readonly IDashboardService _dashboard;
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public StudentController(
        IDashboardService dashboard,
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager)
    {
        _dashboard = dashboard;
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var dashboard = await _dashboard.GetStudentDashboardAsync(StudentId);
        await LoadClassGroupsAsync();
        return View(dashboard);
    }

    public async Task<IActionResult> Profile()
    {
        var user = await _userManager.FindByIdAsync(StudentId);
        if (user is null)
        {
            return NotFound();
        }

        var profile = await _db.StudentProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.UserId == StudentId);

        await LoadClassGroupsAsync();

        return View(new StudentProfileViewModel
        {
            Email = user.Email ?? string.Empty,
            FullName = user.FullName,
            PhoneNumber = user.PhoneNumber,
            ClassGroupId = profile?.ClassGroupId,
            RollNumber = profile?.RollNumber
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(StudentProfileViewModel model)
    {
        await LoadClassGroupsAsync();

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _userManager.FindByIdAsync(StudentId);
        if (user is null)
        {
            return NotFound();
        }

        if (model.ClassGroupId.HasValue &&
            !await _db.ClassGroups.AnyAsync(group => group.Id == model.ClassGroupId.Value && group.IsActive))
        {
            ModelState.AddModelError(nameof(model.ClassGroupId), "Please select a valid class group.");
            return View(model);
        }

        user.FullName = model.FullName;
        user.PhoneNumber = model.PhoneNumber;
        user.ModifiedDate = DateTime.UtcNow;

        var updated = await _userManager.UpdateAsync(user);
        if (!updated.Succeeded)
        {
            foreach (var error in updated.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        var profile = await _db.StudentProfiles.FirstOrDefaultAsync(item => item.UserId == StudentId);
        if (profile is null)
        {
            profile = new StudentProfile { UserId = StudentId, CreatedDate = DateTime.UtcNow };
            _db.StudentProfiles.Add(profile);
        }

        profile.ClassGroupId = model.ClassGroupId;
        profile.RollNumber = model.RollNumber;
        profile.ModifiedDate = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        TempData["Success"] = "Profile updated.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetClassGroup(int classGroupId)
    {
        if (!await _db.ClassGroups.AnyAsync(group => group.Id == classGroupId && group.IsActive))
        {
            TempData["Error"] = "Invalid class group.";
            return RedirectToAction(nameof(Index));
        }

        var profile = await _db.StudentProfiles.FirstOrDefaultAsync(item => item.UserId == StudentId);
        if (profile is null)
        {
            profile = new StudentProfile { UserId = StudentId, CreatedDate = DateTime.UtcNow };
            _db.StudentProfiles.Add(profile);
        }

        profile.ClassGroupId = classGroupId;
        profile.ModifiedDate = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        TempData["Success"] = "Class group updated.";
        return RedirectToAction(nameof(Index));
    }

    public IActionResult History()
    {
        return RedirectToAction("History", "Result");
    }

    public IActionResult AvailableExams()
    {
        return RedirectToAction("Available", "Exam");
    }

    private string StudentId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private async Task LoadClassGroupsAsync()
    {
        ViewBag.ClassGroups = await _db.ClassGroups
            .AsNoTracking()
            .Where(group => group.IsActive)
            .OrderBy(group => group.DisplayOrder)
            .ToListAsync();
    }
}
