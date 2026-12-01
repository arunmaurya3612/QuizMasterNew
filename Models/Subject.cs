using System.ComponentModel.DataAnnotations;

namespace QuizMaster.Models;

public class Subject
{
    public int Id { get; set; }

    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(20)]
    public string Code { get; set; } = string.Empty;

    [Display(Name = "Class Group")]
    public int ClassGroupId { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public DateTime? ModifiedDate { get; set; }

    public ClassGroup? ClassGroup { get; set; }
    public ICollection<Question> Questions { get; set; } = new List<Question>();
    public ICollection<Examination> Examinations { get; set; } = new List<Examination>();
}
