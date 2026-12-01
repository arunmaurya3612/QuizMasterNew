using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuizMaster.Data;
using QuizMaster.Models;
using QuizMaster.ViewModels;

namespace QuizMaster.Controllers;

[AllowAnonymous]
public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ApplicationDbContext _db;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ApplicationDbContext db)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return await RedirectToRoleHome();
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _userManager.FindByEmailAsync(model.Email);
        if (user is null)
        {
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(
            user,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: true);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(
                string.Empty,
                result.IsLockedOut ? "Account locked. Please try again later." : "Invalid email or password.");
            return View(model);
        }

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return LocalRedirect(model.ReturnUrl);
        }

        return await RedirectToRoleHome(user.Id);
    }

    [HttpGet]
    public async Task<IActionResult> Register()
    {
        ViewBag.ClassGroups = await _db.ClassGroups
            .Where(group => group.IsActive)
            .OrderBy(group => group.DisplayOrder)
            .ToListAsync();

        return View(new RegisterViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        ViewBag.ClassGroups = await _db.ClassGroups
            .Where(group => group.IsActive)
            .OrderBy(group => group.DisplayOrder)
            .ToListAsync();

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

        await _signInManager.SignInAsync(user, isPersistent: false);
        TempData["Success"] = "Registration successful. Welcome to Quiz Master!";

        return RedirectToAction("Index", "Student");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        TempData["Success"] = "You have been signed out.";
        return RedirectToAction(nameof(Login));
    }

    public IActionResult AccessDenied()
    {
        return View();
    }

    private async Task<IActionResult> RedirectToRoleHome(string? userId = null)
    {
        var effectiveUserId = userId ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (effectiveUserId is not null)
        {
            var user = await _userManager.FindByIdAsync(effectiveUserId);
            if (user is not null && await _userManager.IsInRoleAsync(user, "Admin"))
            {
                return RedirectToAction("Index", "Admin");
            }
        }

        return RedirectToAction("Index", "Student");
    }
}
