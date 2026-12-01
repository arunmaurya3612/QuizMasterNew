using System.ComponentModel.DataAnnotations;

namespace QuizMaster.Models;

public class Question
{
    public int Id { get; set; }

    [Required]
    [StringLength(500)]
    [Display(Name = "Question")]
    public string Title { get; set; } = string.Empty;

    [Display(Name = "Class Group")]
    public int ClassGroupId { get; set; }

    public int SubjectId { get; set; }

    [Display(Name = "Difficulty")]
    public DifficultyLevel DifficultyLevel { get; set; } = DifficultyLevel.Medium;

    public QuestionStatus Status { get; set; } = QuestionStatus.Active;

    [StringLength(1000)]
    public string? Explanation { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public DateTime? ModifiedDate { get; set; }

    public ClassGroup? ClassGroup { get; set; }
    public Subject? Subject { get; set; }
    public ICollection<QuestionOption> Options { get; set; } = new List<QuestionOption>();
    public ICollection<ExamQuestion> ExamQuestions { get; set; } = new List<ExamQuestion>();
    public ICollection<StudentAnswer> StudentAnswers { get; set; } = new List<StudentAnswer>();
}
