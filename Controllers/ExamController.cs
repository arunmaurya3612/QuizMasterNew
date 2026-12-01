using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuizMaster.Data;
using QuizMaster.Models;
using QuizMaster.Services;
using QuizMaster.ViewModels;

namespace QuizMaster.Controllers;

[Authorize(Roles = "Student")]
public class ExamController : Controller
{
    private readonly IExamService _exams;
    private readonly ApplicationDbContext _db;

    public ExamController(IExamService exams, ApplicationDbContext db)
    {
        _exams = exams;
        _db = db;
    }

    public async Task<IActionResult> Available(int? classGroupId, int? subjectId)
    {
        var profile = await _db.StudentProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.UserId == StudentId);

        var effectiveGroupId = classGroupId ?? profile?.ClassGroupId;
        var exams = await _exams.GetAvailableExamsAsync(StudentId, effectiveGroupId);

        if (subjectId.HasValue)
        {
            exams = exams.Where(exam => exam.SubjectId == subjectId.Value).ToList();
        }

        await LoadLookupsAsync();

        ViewBag.SelectedClassGroupId = effectiveGroupId;
        ViewBag.SelectedSubjectId = subjectId;

        return View(exams);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Start(int id)
    {
        var exam = await _db.Examinations
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == id);

        if (exam is null)
        {
            return NotFound();
        }

        var profile = await _db.StudentProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.UserId == StudentId);

        if (profile?.ClassGroupId.HasValue == true && exam.ClassGroupId != profile.ClassGroupId.Value)
        {
            TempData["Error"] = "This examination is not available for your class group.";
            return RedirectToAction(nameof(Available));
        }

        var existingAttemptId = await _exams.GetExistingAttemptIdAsync(id, StudentId);
        if (existingAttemptId.HasValue)
        {
            var attempt = await _db.ExamAttempts
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.Id == existingAttemptId.Value);

            if (attempt?.Status == AttemptStatus.InProgress)
            {
                return RedirectToAction(nameof(Take), new { id = attempt.Id });
            }

            var result = await _db.Results
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.AttemptId == existingAttemptId.Value);

            if (result is not null)
            {
                return RedirectToAction("Details", "Result", new { id = result.Id });
            }
        }

        var newAttempt = await _exams.StartAttemptAsync(id, StudentId);
        if (newAttempt is null)
        {
            TempData["Error"] = "This exam is not available right now, or you have already attempted it.";
            return RedirectToAction(nameof(Available));
        }

        return RedirectToAction(nameof(Take), new { id = newAttempt.Id });
    }

    public async Task<IActionResult> Take(int id)
    {
        var remaining = await _exams.GetRemainingSecondsAsync(id, StudentId);

        if (remaining <= 0)
        {
            var submitted = await _exams.SubmitAsync(id, StudentId, autoSubmitted: true);
            if (submitted is not null)
            {
                TempData["Success"] = "Time expired. Your exam was submitted automatically.";
                return RedirectToAction("Details", "Result", new { id = submitted.Value.ResultId });
            }

            TempData["Error"] = "This attempt is no longer active.";
            return RedirectToAction(nameof(Available));
        }

        var model = await _exams.GetTakeExamAsync(id, StudentId);
        if (model is null)
        {
            TempData["Error"] = "This attempt is not available.";
            return RedirectToAction(nameof(Available));
        }

        ViewBag.RemainingSeconds = remaining;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveAnswer([FromBody] SaveAnswerRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new { success = false, message = "Invalid answer payload." });
        }

        var saved = await _exams.SaveAnswerAsync(request, StudentId);
        if (!saved)
        {
            return BadRequest(new { success = false, message = "The attempt is no longer active or the option is invalid." });
        }

        return Ok(new
        {
            success = true,
            remainingSeconds = await _exams.GetRemainingSecondsAsync(request.AttemptId, StudentId)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(int attemptId)
    {
        var submitted = await _exams.SubmitAsync(attemptId, StudentId, autoSubmitted: false);
        if (submitted is null)
        {
            TempData["Error"] = "This attempt is no longer active.";
            return RedirectToAction(nameof(Available));
        }

        TempData["Success"] = "Exam submitted successfully.";
        return RedirectToAction("Details", "Result", new { id = submitted.Value.ResultId });
    }

    private string StudentId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private async Task LoadLookupsAsync()
    {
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
    }
}
