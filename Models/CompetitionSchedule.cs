using System.ComponentModel.DataAnnotations;

namespace QuizMaster.Models;

public class CompetitionSchedule
{
    public int Id { get; set; }

    public int ExaminationId { get; set; }

    [Required]
    [StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    public DateTime StartAt { get; set; }

    public DateTime EndAt { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public DateTime? ModifiedDate { get; set; }

    public Examination? Examination { get; set; }
}
