using System.ComponentModel.DataAnnotations;

namespace QuizMaster.Models;

public class VideoItem
{
    public int Id { get; set; }

    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(500)]
    [Display(Name = "YouTube URL")]
    public string YouTubeUrl { get; set; } = string.Empty;

    [StringLength(20)]
    [Display(Name = "YouTube Video ID")]
    public string YouTubeId { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    [Display(Name = "Class Group")]
    public int? ClassGroupId { get; set; }

    public int? SubjectId { get; set; }

    [Display(Name = "Playlist Order")]
    public int DisplayOrder { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    public DateTime CreatedDate { get; set; }

    public DateTime? ModifiedDate { get; set; }

    public ClassGroup? ClassGroup { get; set; }
    public Subject? Subject { get; set; }
}
