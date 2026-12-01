using System.ComponentModel.DataAnnotations;
using QuizMaster.Models;

namespace QuizMaster.ViewModels;

public class ClassGroupViewModel
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    [Display(Name = "Class Group Name")]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string Code { get; set; } = string.Empty;

    [Display(Name = "Display Order")]
    public int DisplayOrder { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;
}

public class SubjectViewModel
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(20)]
    public string Code { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Class Group")]
    public int ClassGroupId { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;
}

public class QuestionViewModel
{
    public int Id { get; set; }

    [Required, StringLength(500)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Class Group")]
    public int ClassGroupId { get; set; }

    [Required]
    public int SubjectId { get; set; }

    public DifficultyLevel DifficultyLevel { get; set; } = DifficultyLevel.Medium;

    public QuestionStatus Status { get; set; } = QuestionStatus.Active;

    [StringLength(1000)]
    public string? Explanation { get; set; }

    [Required]
    [Display(Name = "Option A")]
    public string OptionA { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Option B")]
    public string OptionB { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Option C")]
    public string OptionC { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Option D")]
    public string OptionD { get; set; } = string.Empty;

    [Required]
    [Range(1, 4)]
    [Display(Name = "Correct Option")]
    public int CorrectOption { get; set; } = 1;
}

public class QuestionFilterViewModel
{
    public int? ClassGroupId { get; set; }
    public int? SubjectId { get; set; }
    public DifficultyLevel? DifficultyLevel { get; set; }
    public QuestionStatus? Status { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
}

public class QuestionListItem
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string ClassGroupName { get; set; } = string.Empty;
    public string SubjectName { get; set; } = string.Empty;
    public DifficultyLevel DifficultyLevel { get; set; }
    public QuestionStatus Status { get; set; }
    public string CorrectOptionText { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; }
}

public class ExaminationViewModel
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    [Display(Name = "Exam Name")]
    public string Name { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Class Group")]
    public int ClassGroupId { get; set; }

    [Display(Name = "Subject")]
    public int? SubjectId { get; set; }

    public ExamType ExamType { get; set; } = ExamType.SubjectWise;

    [Display(Name = "Total Questions")]
    public int TotalQuestions { get; set; }

    [Display(Name = "Total Marks")]
    public int TotalMarks { get; set; }

    [Required, Range(1, 100)]
    [Display(Name = "Marks Per Question")]
    public int MarksPerQuestion { get; set; } = 1;

    [Range(0, 100)]
    [Display(Name = "Negative Marks")]
    public int NegativeMarks { get; set; }

    [Required, Range(1, 300)]
    [Display(Name = "Duration (minutes)")]
    public int DurationMinutes { get; set; } = 30;

    [Display(Name = "Start Date & Time")]
    public DateTime StartAt { get; set; } = DateTime.UtcNow.AddHours(1);

    [Display(Name = "End Date & Time")]
    public DateTime EndAt { get; set; } = DateTime.UtcNow.AddDays(7);

    [Range(1, 100)]
    [Display(Name = "Passing Percentage")]
    public int PassingPercentage { get; set; } = 40;

    public ExamStatus Status { get; set; } = ExamStatus.Scheduled;

    [Display(Name = "Shuffle Questions")]
    public bool ShuffleQuestions { get; set; }

    [Display(Name = "Shuffle Options")]
    public bool ShuffleOptions { get; set; }

    [Display(Name = "Allow Answer Review")]
    public bool ShowAnswerReview { get; set; } = true;

    [Display(Name = "Published")]
    public bool IsPublished { get; set; } = true;

    public List<int> SelectedQuestionIds { get; set; } = new();

    public List<ExamQuestionSelection> AvailableQuestions { get; set; } = new();
}

public class ExamQuestionSelection
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public int ClassGroupId { get; set; }
    public string ClassGroupName { get; set; } = string.Empty;
    public int? SubjectId { get; set; }
    public string SubjectName { get; set; } = string.Empty;
    public DifficultyLevel DifficultyLevel { get; set; }
}

public class ExaminationListItem
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ClassGroupName { get; set; } = string.Empty;
    public string SubjectName { get; set; } = string.Empty;
    public ExamType ExamType { get; set; }
    public int TotalQuestions { get; set; }
    public int TotalMarks { get; set; }
    public int DurationMinutes { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public ExamStatus Status { get; set; }
    public int AttemptCount { get; set; }
    public bool IsLive { get; set; }
    public bool IsPublished { get; set; }
}

public class ScheduleViewModel
{
    public int Id { get; set; }

    [Required]
    public int ExaminationId { get; set; }

    [Required, StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    public DateTime StartAt { get; set; } = DateTime.UtcNow;

    public DateTime EndAt { get; set; } = DateTime.UtcNow.AddDays(1);

    public bool IsActive { get; set; } = true;

    public string? ExamName { get; set; }
}
