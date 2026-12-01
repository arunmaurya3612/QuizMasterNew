using System.ComponentModel.DataAnnotations;
using QuizMaster.Models;

namespace QuizMaster.ViewModels;

public class VideoItemViewModel
{
    public int Id { get; set; }

    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(500)]
    [Display(Name = "YouTube URL")]
    public string YouTubeUrl { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    [Display(Name = "Class Group")]
    public int? ClassGroupId { get; set; }

    [Display(Name = "Subject")]
    public int? SubjectId { get; set; }

    [Display(Name = "Playlist Order")]
    public int DisplayOrder { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;
}

public class VideoListItem
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string YouTubeId { get; set; } = string.Empty;
    public string EmbedUrl { get; set; } = string.Empty;
    public string ThumbnailUrl { get; set; } = string.Empty;
    public string WatchUrl { get; set; } = string.Empty;
    public string ClassGroupName { get; set; } = "All classes";
    public string SubjectName { get; set; } = "All subjects";
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; }
}

public class StudentVideoPlaylistViewModel
{
    public List<VideoListItem> Videos { get; set; } = new();
    public List<ClassGroup> ClassGroups { get; set; } = new();
    public List<Subject> Subjects { get; set; } = new();
    public int? ClassGroupId { get; set; }
    public int? SubjectId { get; set; }
    public VideoListItem? SelectedVideo { get; set; }
}
