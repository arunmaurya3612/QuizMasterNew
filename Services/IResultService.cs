using QuizMaster.ViewModels;

namespace QuizMaster.Services;

public interface IResultService
{
    Task<int> CalculateAndPersistAsync(int attemptId, bool autoSubmitted);
    Task<ResultViewModel?> GetResultAsync(int resultId, string? studentId, bool isAdmin = false);
    Task<PagedList<ResultListItem>> GetResultsAsync(
        string? search,
        int? classGroupId,
        int page,
        int pageSize,
        string? studentId = null);
    Task<bool> SetPublishedAsync(int resultId, bool published);
}
