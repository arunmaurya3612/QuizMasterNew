using QuizMaster.Models;
using QuizMaster.ViewModels;

namespace QuizMaster.Services;

public interface IExamService
{
    Task<List<AvailableExamViewModel>> GetAvailableExamsAsync(string studentId, int? classGroupId);
    Task<int?> GetExistingAttemptIdAsync(int examId, string studentId);
    Task<ExamAttempt?> StartAttemptAsync(int examId, string studentId);
    Task<TakeExamViewModel?> GetTakeExamAsync(int attemptId, string studentId);
    Task<bool> SaveAnswerAsync(SaveAnswerRequest request, string studentId);
    Task<(int AttemptId, int ResultId)?> SubmitAsync(int attemptId, string studentId, bool autoSubmitted);
    Task<int> GetRemainingSecondsAsync(int attemptId, string studentId);
}
