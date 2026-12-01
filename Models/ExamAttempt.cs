using System.ComponentModel.DataAnnotations;

namespace QuizMaster.Models;

public class ExamAttempt
{
    public int Id { get; set; }

    public int ExamId { get; set; }

    [Required]
    public string StudentId { get; set; } = string.Empty;

    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? SubmittedAt { get; set; }

    public AttemptStatus Status { get; set; } = AttemptStatus.InProgress;

    [Display(Name = "Time Taken (seconds)")]
    public int TimeTakenSeconds { get; set; }

    public bool SubmittedBySystem { get; set; }

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public DateTime? ModifiedDate { get; set; }

    public Examination? Exam { get; set; }
    public ApplicationUser? Student { get; set; }
    public ICollection<StudentAnswer> StudentAnswers { get; set; } = new List<StudentAnswer>();
    public Result? Result { get; set; }
}
