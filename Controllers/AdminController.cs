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

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IDashboardService _dashboard;
    private readonly IResultService _results;

    public AdminController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        IDashboardService dashboard,
        IResultService results)
    {
        _db = db;
        _userManager = userManager;
        _dashboard = dashboard;
        _results = results;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _dashboard.GetAdminDashboardAsync());
    }

    public async Task<IActionResult> Students(string? search, int page = 1)
    {
        var studentRoleId = await _db.Roles
            .Where(role => role.Name == "Student")
            .Select(role => role.Id)
            .FirstOrDefaultAsync();

        var studentIds = studentRoleId is null
            ? new List<string>()
            : await _db.UserRoles
                .Where(link => link.RoleId == studentRoleId)
                .Select(link => link.UserId)
                .ToListAsync();

        var profiles = await _db.StudentProfiles.AsNoTracking().ToListAsync();
        var groups = await _db.ClassGroups.AsNoTracking().ToDictionaryAsync(group => group.Id, group => group.Name);

        var users = await _db.Users
            .AsNoTracking()
            .Where(user => studentIds.Contains(user.Id))
            .ToListAsync();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            users = users.Where(user =>
                user.FullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                user.Email!.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        var items = users
            .Select(user =>
            {
                var profile = profiles.FirstOrDefault(item => item.UserId == user.Id);
                return new StudentUserListItem
                {
                    Id = user.Id,
                    FullName = user.FullName,
                    Email = user.Email ?? string.Empty,
                    RollNumber = profile?.RollNumber,
                    ClassGroupName = profile?.ClassGroupId.HasValue == true &&
                                     groups.TryGetValue(profile.ClassGroupId.Value, out var name)
                        ? name
                        : "-",
                    CreatedDate = user.CreatedDate
                };
            })
            .OrderBy(item => item.FullName)
            .ToList();

        ViewBag.Search = search;
        return View(new PagedList<StudentUserListItem>(items, page, 10));
    }

    public async Task<IActionResult> CreateStudent()
    {
        await LoadClassGroupsAsync();
        return View(new CreateStudentViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateStudent(CreateStudentViewModel model)
    {
        await LoadClassGroupsAsync();

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (model.ClassGroupId.HasValue &&
            !await _db.ClassGroups.AnyAsync(group => group.Id == model.ClassGroupId.Value && group.IsActive))
        {
            ModelState.AddModelError(nameof(model.ClassGroupId), "Please select a valid class group.");
            return View(model);
        }

        if (await _userManager.FindByEmailAsync(model.Email) is not null)
        {
            ModelState.AddModelError(nameof(model.Email), "An account with this email already exists.");
            return View(model);
        }

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            FullName = model.FullName,
            EmailConfirmed = true,
            CreatedDate = DateTime.UtcNow
        };

        var created = await _userManager.CreateAsync(user, model.Password);
        if (!created.Succeeded)
        {
            foreach (var error in created.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        await _userManager.AddToRoleAsync(user, "Student");
        _db.StudentProfiles.Add(new StudentProfile
        {
            UserId = user.Id,
            ClassGroupId = model.ClassGroupId,
            RollNumber = model.RollNumber,
            CreatedDate = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();

        TempData["Success"] = "Student account created.";
        return RedirectToAction(nameof(Students));
    }

    public async Task<IActionResult> EditStudent(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        var profile = await _db.StudentProfiles.FirstOrDefaultAsync(item => item.UserId == id);
        await LoadClassGroupsAsync();

        return View(new EditStudentViewModel
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber,
            ClassGroupId = profile?.ClassGroupId,
            RollNumber = profile?.RollNumber
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditStudent(EditStudentViewModel model)
    {
        await LoadClassGroupsAsync();

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _userManager.FindByIdAsync(model.Id);
        if (user is null)
        {
            return NotFound();
        }

        var duplicate = await _userManager.FindByEmailAsync(model.Email);
        if (duplicate is not null && duplicate.Id != user.Id)
        {
            ModelState.AddModelError(nameof(model.Email), "Another account already uses this email.");
            return View(model);
        }

        user.FullName = model.FullName;
        user.Email = model.Email;
        user.UserName = model.Email;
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

        var profile = await _db.StudentProfiles.FirstOrDefaultAsync(item => item.UserId == user.Id);
        if (profile is null)
        {
            profile = new StudentProfile { UserId = user.Id, CreatedDate = DateTime.UtcNow };
            _db.StudentProfiles.Add(profile);
        }

        profile.ClassGroupId = model.ClassGroupId;
        profile.RollNumber = model.RollNumber;
        profile.ModifiedDate = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        TempData["Success"] = "Student updated.";
        return RedirectToAction(nameof(Students));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteStudent(string id)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (id == currentUserId)
        {
            TempData["Error"] = "You cannot delete your own account.";
            return RedirectToAction(nameof(Students));
        }

        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        var result = await _userManager.DeleteAsync(user);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
            ? "Student deleted."
            : string.Join("; ", result.Errors.Select(error => error.Description));

        return RedirectToAction(nameof(Students));
    }

    public async Task<IActionResult> Results(string? search, int? classGroupId, int page = 1)
    {
        ViewBag.ClassGroups = await _db.ClassGroups.OrderBy(group => group.DisplayOrder).ToListAsync();
        ViewBag.Search = search;
        ViewBag.ClassGroupId = classGroupId;

        return View(await _results.GetResultsAsync(search, classGroupId, page, 10));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TogglePublish(int id)
    {
        var result = await _db.Results.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id);
        if (result is null)
        {
            return NotFound();
        }

        await _results.SetPublishedAsync(id, !result.IsPublished);
        TempData["Success"] = result.IsPublished ? "Result unpublished." : "Result published.";

        return RedirectToAction(nameof(Results));
    }

    private async Task LoadClassGroupsAsync()
    {
        ViewBag.ClassGroups = await _db.ClassGroups
            .Where(group => group.IsActive)
            .OrderBy(group => group.DisplayOrder)
            .ToListAsync();
    }
}
