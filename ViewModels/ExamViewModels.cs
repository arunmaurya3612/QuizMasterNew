using System.ComponentModel.DataAnnotations;
using QuizMaster.Models;

namespace QuizMaster.ViewModels;

public class AvailableExamViewModel
{
    public int ExamId { get; set; }
    public int ClassGroupId { get; set; }
    public int? SubjectId { get; set; }
    public string ExamName { get; set; } = string.Empty;
    public string ClassGroupName { get; set; } = string.Empty;
    public string SubjectName { get; set; } = string.Empty;
    public ExamType ExamType { get; set; }
    public int TotalQuestions { get; set; }
    public int TotalMarks { get; set; }
    public int DurationMinutes { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public AttemptStatus? AttemptStatus { get; set; }
    public int? ResultId { get; set; }
    public bool CanStart { get; set; }
    public string StatusMessage { get; set; } = string.Empty;
}

public class TakeExamViewModel
{
    public int AttemptId { get; set; }
    public int ExamId { get; set; }
    public string ExamName { get; set; } = string.Empty;
    public DateTime StartedAt { get; set; }
    public DateTime EndsAt { get; set; }
    public int DurationMinutes { get; set; }
    public bool ShuffleOptions { get; set; }
    public List<TakeExamQuestion> Questions { get; set; } = new();
}

public class TakeExamQuestion
{
    public int QuestionId { get; set; }
    public int Number { get; set; }
    public string Title { get; set; } = string.Empty;
    public int Marks { get; set; }
    public int? SelectedOptionId { get; set; }
    public bool MarkedForReview { get; set; }
    public List<TakeExamOption> Options { get; set; } = new();
}

public class TakeExamOption
{
    public int OptionId { get; set; }
    public string Text { get; set; } = string.Empty;
    public int Order { get; set; }
}

public class SaveAnswerRequest
{
    public int AttemptId { get; set; }
    public int QuestionId { get; set; }
    public int? OptionId { get; set; }
    public bool MarkedForReview { get; set; }
}
