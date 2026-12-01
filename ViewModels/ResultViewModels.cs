using QuizMaster.Models;

namespace QuizMaster.ViewModels;

public class ResultViewModel
{
    public int ResultId { get; set; }
    public int AttemptId { get; set; }
    public int ExamId { get; set; }
    public string ExamName { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string ClassGroupName { get; set; } = string.Empty;
    public string SubjectName { get; set; } = string.Empty;
    public DateTime ExaminedAt { get; set; }
    public int TotalQuestions { get; set; }
    public int AttemptedQuestions { get; set; }
    public int CorrectAnswers { get; set; }
    public int IncorrectAnswers { get; set; }
    public int UnansweredQuestions { get; set; }
    public int TotalMarks { get; set; }
    public int ObtainedMarks { get; set; }
    public decimal Percentage { get; set; }
    public ResultStatus Status { get; set; }
    public int TimeTakenSeconds { get; set; }
    public bool IsPublished { get; set; }
    public bool ShowAnswerReview { get; set; }
    public List<AnswerReviewItem> Answers { get; set; } = new();
}

public class AnswerReviewItem
{
    public int Number { get; set; }
    public string QuestionTitle { get; set; } = string.Empty;
    public List<string> Options { get; set; } = new();
    public string? SelectedOptionText { get; set; }
    public string? CorrectOptionText { get; set; }
    public bool IsCorrect { get; set; }
    public bool IsAttempted { get; set; }
    public int MarksObtained { get; set; }
    public string? Explanation { get; set; }
}

public class ResultListItem
{
    public int ResultId { get; set; }
    public int ExamId { get; set; }
    public string ExamName { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string ClassGroupName { get; set; } = string.Empty;
    public string SubjectName { get; set; } = string.Empty;
    public DateTime ExaminedAt { get; set; }
    public int TotalMarks { get; set; }
    public int ObtainedMarks { get; set; }
    public decimal Percentage { get; set; }
    public ResultStatus Status { get; set; }
    public bool IsPublished { get; set; }
}

public class StudentHistoryItem
{
    public int ResultId { get; set; }
    public int ExamId { get; set; }
    public string ExamName { get; set; } = string.Empty;
    public string ClassGroupName { get; set; } = string.Empty;
    public string SubjectName { get; set; } = string.Empty;
    public DateTime ExaminedAt { get; set; }
    public int TotalMarks { get; set; }
    public int ObtainedMarks { get; set; }
    public decimal Percentage { get; set; }
    public ResultStatus Status { get; set; }
    public bool IsPublished { get; set; }
}
