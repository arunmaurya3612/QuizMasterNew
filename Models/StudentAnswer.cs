namespace QuizMaster.Models;

public class StudentAnswer
{
    public int Id { get; set; }

    public int AttemptId { get; set; }

    public int QuestionId { get; set; }

    public int? SelectedOptionId { get; set; }

    public bool IsCorrect { get; set; }

    public int MarksObtained { get; set; }

    public bool MarkedForReview { get; set; }

    public int DisplayOrder { get; set; }

    public DateTime? AnsweredAt { get; set; }
    public DateTime? ModifiedDate { get; set; }

    public ExamAttempt? Attempt { get; set; }
    public Question? Question { get; set; }
    public QuestionOption? SelectedOption { get; set; }
}
