namespace QuizMaster.Services;

public interface IQuestionImportService
{
    Task<(int Imported, List<string> Errors)> ImportAsync(Stream stream, string createdBy);
}
