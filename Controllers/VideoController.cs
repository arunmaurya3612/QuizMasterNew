using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuizMaster.Data;
using QuizMaster.Models;
using QuizMaster.Services;
using QuizMaster.ViewModels;

namespace QuizMaster.Controllers;

public class VideoController : Controller
{
    private readonly ApplicationDbContext _db;

    public VideoController(ApplicationDbContext db)
    {
        _db = db;
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Index()
    {
        var videos = await _db.Videos
            .AsNoTracking()
            .Include(video => video.ClassGroup)
            .Include(video => video.Subject)
            .OrderBy(video => video.DisplayOrder)
            .ThenBy(video => video.Id)
            .ToListAsync();

        return View(videos.Select(ToListItem).ToList());
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create()
    {
        await LoadLookupsAsync();
        var nextOrder = await _db.Videos.AnyAsync()
            ? await _db.Videos.MaxAsync(video => video.DisplayOrder) + 1
            : 1;

        return View(new VideoItemViewModel { DisplayOrder = nextOrder, IsActive = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(VideoItemViewModel model)
    {
        await LoadLookupsAsync();

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (!YouTubeUrlHelper.TryGetVideoId(model.YouTubeUrl, out var videoId))
        {
            ModelState.AddModelError(nameof(model.YouTubeUrl),
                "Enter a valid YouTube link, e.g. https://www.youtube.com/watch?v=VIDEO_ID or https://youtu.be/VIDEO_ID.");
            return View(model);
        }

        if (!await ValidateSelectionAsync(model))
        {
            return View(model);
        }

        _db.Videos.Add(new VideoItem
        {
            Title = model.Title.Trim(),
            YouTubeUrl = model.YouTubeUrl.Trim(),
            YouTubeId = videoId,
            Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
            ClassGroupId = model.ClassGroupId,
            SubjectId = model.SubjectId,
            DisplayOrder = model.DisplayOrder,
            IsActive = model.IsActive,
            CreatedDate = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        TempData["Success"] = "Video added to the playlist.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id)
    {
        var video = await _db.Videos.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id);
        if (video is null)
        {
            return NotFound();
        }

        await LoadLookupsAsync();
        return View(new VideoItemViewModel
        {
            Id = video.Id,
            Title = video.Title,
            YouTubeUrl = video.YouTubeUrl,
            Description = video.Description,
            ClassGroupId = video.ClassGroupId,
            SubjectId = video.SubjectId,
            DisplayOrder = video.DisplayOrder,
            IsActive = video.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(VideoItemViewModel model)
    {
        await LoadLookupsAsync();

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var video = await _db.Videos.FirstOrDefaultAsync(item => item.Id == model.Id);
        if (video is null)
        {
            return NotFound();
        }

        if (!YouTubeUrlHelper.TryGetVideoId(model.YouTubeUrl, out var videoId))
        {
            ModelState.AddModelError(nameof(model.YouTubeUrl), "Enter a valid YouTube watch, embed, shorts or youtu.be link.");
            return View(model);
        }

        if (!await ValidateSelectionAsync(model))
        {
            return View(model);
        }

        video.Title = model.Title.Trim();
        video.YouTubeUrl = model.YouTubeUrl.Trim();
        video.YouTubeId = videoId;
        video.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        video.ClassGroupId = model.ClassGroupId;
        video.SubjectId = model.SubjectId;
        video.DisplayOrder = model.DisplayOrder;
        video.IsActive = model.IsActive;
        video.ModifiedDate = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        TempData["Success"] = "Playlist video updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var video = await _db.Videos.FindAsync(id);
        if (video is null)
        {
            return NotFound();
        }

        _db.Videos.Remove(video);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Video removed from the playlist.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var video = await _db.Videos.FindAsync(id);
        if (video is null)
        {
            return NotFound();
        }

        video.IsActive = !video.IsActive;
        video.ModifiedDate = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        TempData["Success"] = video.IsActive ? "Video is now visible to students." : "Video hidden from students.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Move(int id, int direction)
    {
        var videos = await _db.Videos
            .OrderBy(video => video.DisplayOrder)
            .ThenBy(video => video.Id)
            .ToListAsync();

        var index = videos.FindIndex(video => video.Id == id);
        var swapIndex = index + direction;

        if (index >= 0 && swapIndex >= 0 && swapIndex < videos.Count)
        {
            (videos[index].DisplayOrder, videos[swapIndex].DisplayOrder) =
                (videos[swapIndex].DisplayOrder, videos[index].DisplayOrder);
            videos[index].ModifiedDate = DateTime.UtcNow;
            videos[swapIndex].ModifiedDate = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            TempData["Success"] = "Playlist order updated.";
        }

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Student")]
    public async Task<IActionResult> Playlist(int? classGroupId, int? subjectId, int? id)
    {
        var profile = await _db.StudentProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.UserId == StudentId);

        // 0 means the student explicitly chose "All classes"; otherwise default to their class group.
        var selectedClassGroupId = classGroupId == 0
            ? (int?)null
            : classGroupId ?? profile?.ClassGroupId;
        var selectedSubjectId = subjectId == 0 ? (int?)null : subjectId;

        var query = _db.Videos
            .AsNoTracking()
            .Include(video => video.ClassGroup)
            .Include(video => video.Subject)
            .Where(video => video.IsActive);

        if (selectedClassGroupId.HasValue)
        {
            query = query.Where(video =>
                !video.ClassGroupId.HasValue || video.ClassGroupId == selectedClassGroupId.Value);
        }

        if (selectedSubjectId.HasValue)
        {
            query = query.Where(video =>
                !video.SubjectId.HasValue || video.SubjectId == selectedSubjectId.Value);
        }

        var videos = (await query
                .OrderBy(video => video.DisplayOrder)
                .ThenBy(video => video.Id)
                .ToListAsync())
            .Select(ToListItem)
            .ToList();

        var selectedVideo = id.HasValue
            ? videos.FirstOrDefault(video => video.Id == id.Value) ?? videos.FirstOrDefault()
            : videos.FirstOrDefault();

        var model = new StudentVideoPlaylistViewModel
        {
            Videos = videos,
            SelectedVideo = selectedVideo,
            ClassGroupId = selectedClassGroupId,
            SubjectId = selectedSubjectId,
            ClassGroups = await _db.ClassGroups
                .AsNoTracking()
                .Where(group => group.IsActive)
                .OrderBy(group => group.DisplayOrder)
                .ToListAsync(),
            Subjects = await _db.Subjects
                .AsNoTracking()
                .Where(subject => subject.IsActive)
                .OrderBy(subject => subject.Name)
                .ToListAsync()
        };

        return View(model);
    }

    private string StudentId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private async Task<bool> ValidateSelectionAsync(VideoItemViewModel model)
    {
        if (model.ClassGroupId.HasValue &&
            !await _db.ClassGroups.AnyAsync(group => group.Id == model.ClassGroupId.Value && group.IsActive))
        {
            ModelState.AddModelError(nameof(model.ClassGroupId), "Select a valid active class group.");
            return false;
        }

        if (model.SubjectId.HasValue)
        {
            var valid = await _db.Subjects.AnyAsync(subject =>
                subject.Id == model.SubjectId.Value &&
                subject.IsActive &&
                (!model.ClassGroupId.HasValue || subject.ClassGroupId == model.ClassGroupId.Value));

            if (!valid)
            {
                ModelState.AddModelError(nameof(model.SubjectId), "Select a valid subject for this class group.");
                return false;
            }
        }

        return true;
    }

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

    private static VideoListItem ToListItem(VideoItem video) => new()
    {
        Id = video.Id,
        Title = video.Title,
        Description = video.Description,
        YouTubeId = video.YouTubeId,
        EmbedUrl = YouTubeUrlHelper.EmbedUrl(video.YouTubeId),
        ThumbnailUrl = YouTubeUrlHelper.ThumbnailUrl(video.YouTubeId),
        WatchUrl = YouTubeUrlHelper.WatchUrl(video.YouTubeId),
        ClassGroupName = video.ClassGroup?.Name ?? "All classes",
        SubjectName = video.Subject?.Name ?? "All subjects",
        DisplayOrder = video.DisplayOrder,
        IsActive = video.IsActive
    };
}
