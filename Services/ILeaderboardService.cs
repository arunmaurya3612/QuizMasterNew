using QuizMaster.ViewModels;

namespace QuizMaster.Services;

public interface ILeaderboardService
{
    Task RebuildForExamAsync(int examId);
    Task<LeaderboardViewModel> GetLeaderboardAsync(int? examId, int? classGroupId, int? subjectId, string? currentStudentId);
}
