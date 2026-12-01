namespace QuizMaster.Models;

public class ExamQuestion
{
    public int Id { get; set; }

    public int ExamId { get; set; }

    public int QuestionId { get; set; }

    public int Marks { get; set; } = 1;

    public int DisplayOrder { get; set; }

    public Examination? Exam { get; set; }
    public Question? Question { get; set; }
}
