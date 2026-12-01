using System.ComponentModel.DataAnnotations;

namespace QuizMaster.Models;

public class StudentProfile
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    [Display(Name = "Class Group")]
    public int? ClassGroupId { get; set; }

    [StringLength(50)]
    [Display(Name = "Roll Number")]
    public string? RollNumber { get; set; }

    [StringLength(20)]
    public string? Phone { get; set; }

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public DateTime? ModifiedDate { get; set; }

    public ApplicationUser? User { get; set; }
    public ClassGroup? ClassGroup { get; set; }
}
