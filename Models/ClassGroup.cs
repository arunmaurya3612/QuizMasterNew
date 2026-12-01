using System.ComponentModel.DataAnnotations;

namespace QuizMaster.Models;

public class ClassGroup
{
    public int Id { get; set; }

    [Required]
    [StringLength(100)]
    [Display(Name = "Class Group")]
    public string Name { get; set; } = string.Empty;

    [StringLength(20)]
    public string Code { get; set; } = string.Empty;

    [Display(Name = "Display Order")]
    public int DisplayOrder { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public DateTime? ModifiedDate { get; set; }

    public ICollection<Subject> Subjects { get; set; } = new List<Subject>();
    public ICollection<Question> Questions { get; set; } = new List<Question>();
    public ICollection<Examination> Examinations { get; set; } = new List<Examination>();
    public ICollection<StudentProfile> StudentProfiles { get; set; } = new List<StudentProfile>();
}
