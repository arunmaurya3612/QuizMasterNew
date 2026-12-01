namespace QuizMaster.Models;

public class Result
{
    public int Id { get; set; }

    public int AttemptId { get; set; }

    public int ExamId { get; set; }

    public string StudentId { get; set; } = string.Empty;

    public int TotalQuestions { get; set; }

    public int AttemptedQuestions { get; set; }

    public int CorrectAnswers { get; set; }

    public int IncorrectAnswers { get; set; }

    public int UnansweredQuestions { get; set; }

    public int TotalMarks { get; set; }

    public int ObtainedMarks { get; set; }

    public decimal Percentage { get; set; }

    public ResultStatus Status { get; set; } = ResultStatus.Pending;

    public int TimeTakenSeconds { get; set; }

    public DateTime ExaminedAt { get; set; } = DateTime.UtcNow;

    public bool IsPublished { get; set; }

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public DateTime? ModifiedDate { get; set; }

    public ExamAttempt? Attempt { get; set; }
    public Examination? Exam { get; set; }
    public ApplicationUser? Student { get; set; }
}
