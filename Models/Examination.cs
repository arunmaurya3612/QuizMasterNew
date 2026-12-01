using System.ComponentModel.DataAnnotations;

namespace QuizMaster.Models;

public class Examination
{
    public int Id { get; set; }

    [Required]
    [StringLength(150)]
    [Display(Name = "Exam Name")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Class Group")]
    public int ClassGroupId { get; set; }

    [Display(Name = "Subject")]
    public int? SubjectId { get; set; }

    [Display(Name = "Exam Type")]
    public ExamType ExamType { get; set; } = ExamType.SubjectWise;

    [Display(Name = "Total Questions")]
    public int TotalQuestions { get; set; }

    [Display(Name = "Total Marks")]
    public int TotalMarks { get; set; }

    [Display(Name = "Marks Per Question")]
    public int MarksPerQuestion { get; set; } = 1;

    [Display(Name = "Negative Marks")]
    public int NegativeMarks { get; set; }

    [Display(Name = "Duration (minutes)")]
    public int DurationMinutes { get; set; } = 30;

    [Display(Name = "Start Date & Time")]
    public DateTime StartAt { get; set; }

    [Display(Name = "End Date & Time")]
    public DateTime EndAt { get; set; }

    [Display(Name = "Passing Percentage")]
    [Range(1, 100)]
    public int PassingPercentage { get; set; } = 40;

    public ExamStatus Status { get; set; } = ExamStatus.Scheduled;

    [Display(Name = "Shuffle Questions")]
    public bool ShuffleQuestions { get; set; }

    [Display(Name = "Shuffle Options")]
    public bool ShuffleOptions { get; set; }

    [Display(Name = "Allow Answer Review")]
    public bool ShowAnswerReview { get; set; } = true;

    [Display(Name = "Published")]
    public bool IsPublished { get; set; }

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public DateTime? ModifiedDate { get; set; }

    public ClassGroup? ClassGroup { get; set; }
    public Subject? Subject { get; set; }
    public ICollection<ExamQuestion> ExamQuestions { get; set; } = new List<ExamQuestion>();
    public ICollection<ExamAttempt> ExamAttempts { get; set; } = new List<ExamAttempt>();
    public ICollection<Result> Results { get; set; } = new List<Result>();
    public ICollection<Leaderboard> Leaderboards { get; set; } = new List<Leaderboard>();
    public ICollection<CompetitionSchedule> CompetitionSchedules { get; set; } = new List<CompetitionSchedule>();
}
