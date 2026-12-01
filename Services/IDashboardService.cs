using QuizMaster.ViewModels;

namespace QuizMaster.Services;

public interface IDashboardService
{
    Task<AdminDashboardViewModel> GetAdminDashboardAsync();
    Task<StudentDashboardViewModel> GetStudentDashboardAsync(string studentId);
}
