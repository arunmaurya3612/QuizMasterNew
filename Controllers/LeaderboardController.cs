using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuizMaster.Data;
using QuizMaster.Services;

namespace QuizMaster.Controllers;

[Authorize]
public class LeaderboardController : Controller
{
    private readonly ILeaderboardService _leaderboard;
    private readonly ApplicationDbContext _db;

    public LeaderboardController(ILeaderboardService leaderboard, ApplicationDbContext db)
    {
        _leaderboard = leaderboard;
        _db = db;
    }

    public async Task<IActionResult> Index(int? examId, int? classGroupId, int? subjectId)
    {
        var model = await _leaderboard.GetLeaderboardAsync(
            examId,
            classGroupId,
            subjectId,
            User.IsInRole("Admin") ? null : User.FindFirstValue(ClaimTypes.NameIdentifier));

        ViewBag.ClassGroups = await _db.ClassGroups
            .AsNoTracking()
            .Where(group => group.IsActive)
            .OrderBy(group => group.DisplayOrder)
            .ToListAsync();

        ViewBag.Subjects = await _db.Subjects
            .AsNoTracking()
            .Where(subject => subject.IsActive)
            .OrderBy(subject => subject.Name)
            .ToListAsync();

        ViewBag.Examinations = await _db.Examinations
            .AsNoTracking()
            .OrderBy(exam => exam.Name)
            .ToListAsync();

        ViewBag.ExamId = examId;
        ViewBag.ClassGroupId = classGroupId;
        ViewBag.SubjectId = subjectId;
        ViewBag.IsAdmin = User.IsInRole("Admin");

        return View(model);
    }
}
